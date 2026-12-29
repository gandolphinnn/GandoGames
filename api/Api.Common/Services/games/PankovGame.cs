using System.Text.Json;
using static Api.Common.Pankov;
using static Api.Common.PankovPhase;

namespace Api.Common;

internal static class PankovGame
{
	internal static PankovGameState Start(GamePlayer[] players)
	{
		PankovPlayer[] seats = Array.ConvertAll<GamePlayer, PankovPlayer>(players, p => new()
		{
			Id = p.Id, EntityId = p.EntityId, Name = p.Name, Type = p.Type,
			Icon = p.Icon, Theme = p.Theme, Language = p.Language
		});
		return Bots(new(GamePhase.Playing, seats, Random.Shared.Next(seats.Length), DateTimeOffset.UtcNow,
			null, TurnStart, null, null, 0));
	}

	internal static PankovGameState View(PankovGameState state, string id) => state with
	{
		CurrentRoll = state.Players[state.CurrentPlayerIndex].Id == id ? state.CurrentRoll : null,
		PreviousTurn = state.PreviousTurn is PankovTurn turn ? turn with { ActualRoll = null } : null
	};

	internal static PankovGameState Apply(PankovGameState state, string id, string action, JsonElement data)
	{
		if (action == "continue" && state.GamePhase == Result && state.RevealResult is RevealResult reveal)
		{
			int loser = reveal.LoserIndex;
			return Bots(NextRound(state, state.Players[loser].Lives > 0 ? loser : Next(state, loser)));
		}
		if (state.Players[state.CurrentPlayerIndex].Id != id) return state;
		if (state.GamePhase == TurnStart)
		{
			if (action == "roll") return state with { CurrentRoll = RollPankovDices(), GamePhase = Rolled };
			if (action == "challenge" && state.PreviousTurn != null) return Challenge(state);
		}
		if (action == "declare" && state.GamePhase == Rolled && data.ValueKind == JsonValueKind.Object
			&& data.TryGetProperty("declaration", out JsonElement value) && value.ValueKind == JsonValueKind.Number
			&& value.TryGetInt32(out int roll) && GetValidDeclarations(state.PreviousTurn?.Declaration).Contains((RollValue)roll))
			return Bots(Declare(state, (RollValue)roll));
		return state;
	}

	private static int Next(PankovGameState state, int index)
	{
		for (int offset = 1; offset <= state.Players.Length; offset++)
		{
			int next = (index + offset) % state.Players.Length;
			if (state.Players[next].Lives > 0) return next;
		}
		return index;
	}

	private static PankovGameState NextRound(PankovGameState state, int index)
	{
		PankovPlayer[] alive = state.Players.Where(p => p.Lives > 0).ToArray();
		if (alive.Length <= 1) return state with { GamePhase = GameOver, WinnerName = alive.FirstOrDefault()?.Name };
		return state with
		{
			GamePhase = TurnStart, CurrentPlayerIndex = index, PreviousTurn = null,
			CurrentRoll = null, RevealResult = null, PankovStreak = 0
		};
	}

	private static PankovGameState Declare(PankovGameState state, RollValue value) => state with
	{
		PreviousTurn = new(state.CurrentPlayerIndex, value, state.PreviousTurn?.Declaration, state.CurrentRoll),
		PankovStreak = value == PANKOV_VALUE ? state.PankovStreak + 1 : 0,
		CurrentRoll = null, CurrentPlayerIndex = Next(state, state.CurrentPlayerIndex), GamePhase = TurnStart
	};

	private static PankovGameState Challenge(PankovGameState state)
	{
		PankovTurn turn = state.PreviousTurn!;
		bool lied = turn.Declaration != turn.ActualRoll;
		int loser = lied ? turn.PlayerIndex : state.CurrentPlayerIndex;
		int lost = !lied && turn.Declaration == PANKOV_VALUE ? Math.Max(1, state.PankovStreak) : 1;
		state.Players[loser].Lives = Math.Max(0, state.Players[loser].Lives - lost);
		return state with
		{
			GamePhase = Result, RevealResult = new(turn.Declaration, turn.ActualRoll!.Value, lied, loser, lost)
		};
	}

	internal static PankovGameState Remove(PankovGameState state, string id)
	{
		int index = Array.FindIndex(state.Players, p => p.Id == id);
		if (index < 0) return state;
		bool current = state.CurrentPlayerIndex == index;
		PankovPlayer[] players = state.Players.Where(p => p.Id != id).ToArray();
		int Adjust(int i) => (i > index ? i - 1 : i) % players.Length;
		state = state with { Players = players, CurrentPlayerIndex = Adjust(state.CurrentPlayerIndex) };
		if (players[state.CurrentPlayerIndex].Lives == 0)
			state = state with { CurrentPlayerIndex = Next(state, state.CurrentPlayerIndex) };
		if (players.Count(p => p.Lives > 0) <= 1 || state.PreviousTurn?.PlayerIndex == index
			|| state.RevealResult?.LoserIndex == index || current && state.GamePhase == Rolled)
			return Bots(NextRound(state, state.CurrentPlayerIndex));
		return Bots(state with
		{
			PreviousTurn = state.PreviousTurn is PankovTurn turn ? turn with { PlayerIndex = Adjust(turn.PlayerIndex) } : null,
			RevealResult = state.RevealResult is RevealResult result ? result with { LoserIndex = Adjust(result.LoserIndex) } : null
		});
	}

	private static PankovGameState Bots(PankovGameState state)
	{
		while (state.GamePhase == TurnStart && state.Players[state.CurrentPlayerIndex] is { Type: PlayerType.Bot } bot)
		{
			PankovBot strategy = new(bot.Id);
			if (state.PreviousTurn != null && strategy.Challenge(state.PreviousTurn)) return Challenge(state);
			RollValue roll = RollPankovDices();
			RollValue declaration = strategy.Declare(roll, GetValidDeclarations(state.PreviousTurn?.Declaration));
			state = Declare(state with { CurrentRoll = roll }, declaration);
		}
		return state;
	}
}
