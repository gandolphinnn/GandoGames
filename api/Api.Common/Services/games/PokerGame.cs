using System.Text.Json;
using static Api.Common.Poker;
using static Api.Common.PokerPhase;

namespace Api.Common;

internal static class PokerGame
{
	internal static PokerGameState Start(GamePlayer[] players)
	{
		PokerPlayer[] seats = Array.ConvertAll<GamePlayer, PokerPlayer>(players, p => new()
		{
			Id = p.Id, EntityId = p.EntityId, Type = p.Type, Name = p.Name, Theme = p.Theme,
			Icon = p.Icon, Language = p.Language, Chips = DEFAULT_BIG_BLIND * STARTING_BLINDS
		});
		return Deal(new(GamePhase.Playing, seats, 0, DateTimeOffset.UtcNow, null, PreFlop, [], [], 0, 0, 0, DEFAULT_BIG_BLIND));
	}

	internal static PokerGameState View(PokerGameState state, string id)
	{
		bool betting = state.GamePhase is PreFlop or Flop or Turn or River;
		bool reveal = state.GamePhase == Showdown && state.Players.Count(p => !p.Folded) > 1;
		PokerPlayer[] players = Array.ConvertAll<PokerPlayer, PokerPlayer>(state.Players, p => new()
		{
			Id = p.Id, EntityId = p.EntityId, Type = p.Type, Name = p.Name, Theme = p.Theme,
			Icon = p.Icon, Language = p.Language, Chips = p.Chips, Folded = p.Folded, HasActed = p.HasActed,
			IsAllIn = p.IsAllIn, StreetBet = p.StreetBet, Cards = p.Id == id || reveal && !p.Folded ? p.Cards : [],
			Combo = !p.Folded && (reveal || betting && p.Id == id)
				? p.Combo ?? DescribeHand(EvaluateHand([.. p.Cards, .. state.CommunityCards]))
				: null
		});
		return state with { Players = players, Deck = [] };
	}

	private static bool Active(PokerPlayer p) => !p.Folded && !p.IsAllIn && p.Chips > 0;

	private static int Next(PokerGameState state, int after)
	{
		for (int offset = 1; offset <= state.Players.Length; offset++)
		{
			int index = (after + offset) % state.Players.Length;
			if (Active(state.Players[index])) return index;
		}
		return after;
	}

	private static int Bet(PokerPlayer player, int amount)
	{
		int payment = Math.Min(amount, player.Chips);
		player.Chips -= payment;
		player.StreetBet += payment;
		player.IsAllIn = player.Chips == 0;
		return payment;
	}

	private static PokerGameState Deal(PokerGameState state)
	{
		Deck deck = new();
		deck.Shuffle();
		foreach (PokerPlayer p in state.Players)
		{
			p.Cards = deck.Draw(2);
			p.Combo = null;
			p.StreetBet = 0;
			p.Folded = p.HasActed = p.IsAllIn = false;
		}
		int count = state.Players.Length;
		long elapsed = (long)(DateTimeOffset.UtcNow - state.StartedAt).TotalMilliseconds;
		// Once the blind covers the entire table, further doubling cannot affect a bet.
		int blind = BlindForElapsed(BLINDS_DOUBLING_MINUTES, Math.Min(elapsed, 8L * BLINDS_DOUBLING_MINUTES * 60_000));
		int small = (state.DealerIndex + 1) % count;
		int big = (state.DealerIndex + 2) % count;
		int pot = Bet(state.Players[small], blind / 2) + Bet(state.Players[big], blind);
		state = state with
		{
			GamePhase = PreFlop, Result = null, Deck = deck.Draw(5), CommunityCards = [], Pot = pot,
			BigBlind = blind, CurrentBet = blind, CurrentPlayerIndex = Next(state, big)
		};
		return state.Players.Any(Active) ? state : Advance(state);
	}

	internal static PokerGameState Apply(PokerGameState state, string id, string action, JsonElement data)
	{
		if (action == "next-hand" && state.GamePhase == Showdown) return NextHand(state);
		if (state.GamePhase is Showdown or GameOver) return state;
		PokerPlayer player = state.Players[state.CurrentPlayerIndex];
		if (player.Id != id || !Active(player)) return state;
		int call = state.CurrentBet - player.StreetBet;
		int payment;
		switch (action)
		{
			case "fold":
				player.Folded = true;
				payment = 0;
				break;
			case "check" when call == 0:
				payment = 0;
				break;
			case "call" when call > 0:
				payment = Bet(player, call);
				break;
			case "raise":
				int amount = state.BigBlind;
				if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("amount", out JsonElement value)
					&& (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out amount))) return state;
				payment = Bet(player, (int)Math.Min(player.Chips, (long)call + Math.Max(amount, state.BigBlind)));
				break;
			case "all-in":
				payment = Bet(player, player.Chips);
				break;
			default:
				return state;
		}
		if (player.StreetBet > state.CurrentBet)
		{
			state = state with { CurrentBet = player.StreetBet };
			foreach (PokerPlayer other in state.Players.Where(Active)) other.HasActed = false;
		}
		player.HasActed = true;
		return Advance(state with { Pot = state.Pot + payment });
	}

	private static PokerGameState Advance(PokerGameState state)
	{
		PokerPlayer[] contenders = state.Players.Where(p => !p.Folded).ToArray();
		if (contenders.Length == 1)
			return state with { GamePhase = Showdown, Result = new([contenders[0].Id], state.Pot) };
		if (state.Players.Any(p => Active(p) && (!p.HasActed || p.StreetBet != state.CurrentBet)))
			return state with { CurrentPlayerIndex = Next(state, state.CurrentPlayerIndex) };

		foreach (PokerPlayer player in state.Players)
		{
			player.StreetBet = 0;
			player.HasActed = false;
		}
		state = state with { CurrentBet = 0 };
		do
		{
			if (state.GamePhase == River)
			{
				Dictionary<string, HandRank> ranks = contenders.ToDictionary(p => p.Id, p => EvaluateHand([.. p.Cards, .. state.CommunityCards]));
				HandRank best = ranks.Values.Max(Comparer<HandRank>.Create(CompareHandRanks))!;
				string[] winners = ranks.Where(pair => CompareHandRanks(pair.Value, best) == 0).Select(pair => pair.Key).ToArray();
				foreach (PokerPlayer player in contenders) player.Combo = DescribeHand(ranks[player.Id]);
				return state with { GamePhase = Showdown, Result = new(winners, state.Pot) };
			}
			int draw = state.GamePhase == PreFlop ? 3 : 1;
			state = state with
			{
				CommunityCards = [.. state.CommunityCards, .. state.Deck[..draw]],
				Deck = state.Deck[draw..], GamePhase = state.GamePhase switch { PreFlop => Flop, Flop => Turn, _ => River }
			};
		} while (!state.Players.Any(Active));
		return state with { CurrentPlayerIndex = Next(state, state.DealerIndex) };
	}

	private static PokerGameState NextHand(PokerGameState state)
	{
		PokerHandResult result = state.Result!;
		int share = Math.DivRem(result.PotAmount, result.Winners.Length, out int remainder);
		foreach (string id in result.Winners)
		{
			PokerPlayer? winner = Array.Find(state.Players, p => p.Id == id);
			if (winner != null) winner.Chips += share + (id == result.Winners[0] ? remainder : 0);
		}
		int dealer = (state.DealerIndex + 1) % state.Players.Length;
		PokerPlayer[] players = state.Players.Where(p => p.Chips > 0).ToArray();
		state = state with { Pot = 0, Players = players, DealerIndex = dealer < players.Length ? dealer : 0 };
		return players.Length <= 1
			? state with { GamePhase = GameOver, CurrentPlayerIndex = 0, WinnerName = players.FirstOrDefault()?.Name }
			: Deal(state);
	}

	internal static PokerGameState Remove(PokerGameState state, string id)
	{
		int index = Array.FindIndex(state.Players, p => p.Id == id);
		if (index < 0) return state;
		if (state.GamePhase is not (Showdown or GameOver))
		{
			state.Players[index].Folded = true;
			if (index == state.CurrentPlayerIndex || state.Players.Count(p => !p.Folded) == 1)
				state = Advance(state);
		}
		PokerPlayer[] remaining = state.Players.Where(p => p.Id != id).ToArray();
		if (remaining.Length <= 1)
			return state with { Players = remaining, GamePhase = GameOver, CurrentPlayerIndex = 0, DealerIndex = 0, WinnerName = remaining.FirstOrDefault()?.Name };
		int dealer = state.DealerIndex - (index <= state.DealerIndex ? 1 : 0);
		int current = state.CurrentPlayerIndex - (index < state.CurrentPlayerIndex ? 1 : 0);
		return state with
		{
			Players = remaining, CurrentPlayerIndex = current % remaining.Length,
			DealerIndex = (dealer + remaining.Length) % remaining.Length
		};
	}
}
