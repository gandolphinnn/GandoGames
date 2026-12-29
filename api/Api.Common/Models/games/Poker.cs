using System.Text.Json.Serialization;

namespace Api.Common;

public enum PokerPhase
{
	[JsonStringEnumMemberName("pre-flop")] PreFlop,
	Flop, Turn, River, Showdown,
	[JsonStringEnumMemberName("game-over")] GameOver
}

public sealed class PokerPlayer : GamePlayer
{
	public int Chips { get; set; }
	public Card[] Cards { get; set; } = [];
	public PokerCombo? Combo { get; set; }
	public int StreetBet { get; set; }
	public bool Folded { get; set; }
	public bool HasActed { get; set; }
	public bool IsAllIn { get; set; }
}

public sealed record PokerCombo(string Description, string? Rank = null, string? SecondRank = null);
public sealed record PokerHandResult(string[] Winners, int PotAmount);
public sealed record PokerGameState(GamePhase Phase, PokerPlayer[] Players, int CurrentPlayerIndex,
	DateTimeOffset StartedAt, string? WinnerName, PokerPhase GamePhase, Card[] CommunityCards, Card[] Deck,
	int Pot, int CurrentBet, int DealerIndex, int BigBlind, PokerHandResult? Result = null)
	: GameState<PokerPlayer>(Phase, Players, CurrentPlayerIndex, StartedAt, WinnerName);

public sealed record HandRank(int Category, int[] Tiebreakers);

public static class Poker
{
	public const int DEFAULT_BIG_BLIND = 20;
	public const int BLINDS_DOUBLING_MINUTES = 5;
	public const int STARTING_BLINDS = 15;

	public static int BlindForElapsed(int doublingMinutes, long elapsedMs)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(doublingMinutes);
		long doublings = Math.Max(0, elapsedMs) / 60_000 / doublingMinutes;
		return checked((int)(DEFAULT_BIG_BLIND * Math.Pow(2, doublings)));
	}

	public static int CompareHandRanks(HandRank a, HandRank b)
	{
		if (a.Category != b.Category) return a.Category - b.Category;
		for (int i = 0; i < Math.Max(a.Tiebreakers.Length, b.Tiebreakers.Length); i++)
		{
			int diff = a.Tiebreakers.ElementAtOrDefault(i) - b.Tiebreakers.ElementAtOrDefault(i);
			if (diff != 0) return diff;
		}
		return 0;
	}

	/// <summary>Pick the strongest five cards, also supporting a partial hand before the flop.</summary>
	public static HandRank EvaluateHand(Card[] cards)
	{
		if (cards.Length <= 5) return EvaluateFive(cards);
		Card[] selected = new Card[5];
		HandRank? best = null;

		void Choose(int start, int count)
		{
			if (count == selected.Length)
			{
				HandRank rank = EvaluateFive(selected);
				if (best == null || CompareHandRanks(rank, best) > 0) best = rank;
				return;
			}
			for (int i = start; i <= cards.Length - (selected.Length - count); i++)
			{
				selected[count] = cards[i];
				Choose(i + 1, count + 1);
			}
		}

		Choose(0, 0);
		return best!;
	}

	private static HandRank EvaluateFive(Card[] cards)
	{
		int[] values = cards.Select(c => (int)c.Rank).OrderDescending().ToArray();
		bool flush = cards.Length == 5 && cards.All(c => c.Suit == cards[0].Suit);
		IGrouping<int, int>[] groups = values.GroupBy(v => v)
			.OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).ToArray();
		bool wheel = values is [14, 5, 4, 3, 2];
		bool straight = wheel || groups.Length == 5 && values[0] - values[4] == 4;
		int[] straightValues = wheel ? [5, 4, 3, 2, 1] : values;
		int[] tiebreakers = groups.SelectMany(g => g).ToArray();
		int top = groups.FirstOrDefault()?.Count() ?? 1;
		int second = groups.ElementAtOrDefault(1)?.Count() ?? 0;

		if (flush && straight) return new(8, straightValues);
		if (top == 4) return new(7, tiebreakers);
		if (top == 3 && second == 2) return new(6, tiebreakers);
		if (flush) return new(5, values);
		if (straight) return new(4, straightValues);
		if (top == 3) return new(3, tiebreakers);
		if (top == 2 && second == 2) return new(2, tiebreakers);
		if (top == 2) return new(1, tiebreakers);
		return new(0, values);
	}

	public static PokerCombo DescribeHand(HandRank rank)
	{
		string Label(int index) => rank.Tiebreakers[index] switch
		{
			14 => "A", 13 => "K", 12 => "Q", 11 => "J",
			int value => value.ToString()
		};
		const string prefix = "GAME.POKER.COMBO.";
		return rank.Category switch
		{
			8 when rank.Tiebreakers[0] == 14 => new(prefix + "ROYAL_FLUSH"),
			8 => new(prefix + "STRAIGHT_FLUSH", Label(0)),
			7 => new(prefix + "FOUR_OF_A_KIND", Label(0)),
			6 => new(prefix + "FULL_HOUSE", Label(0), Label(3)),
			5 => new(prefix + "FLUSH", Label(0)),
			4 => new(prefix + "STRAIGHT", Label(0)),
			3 => new(prefix + "THREE_OF_A_KIND", Label(0)),
			2 => new(prefix + "TWO_PAIR", Label(0), Label(2)),
			1 => new(prefix + "PAIR", Label(0)),
			_ => new(prefix + "HIGH_CARD", Label(0))
		};
	}
}
