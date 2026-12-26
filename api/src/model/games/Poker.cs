using System.Text.Json.Serialization;

namespace api;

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
	public int StreetBet { get; set; }
	public bool Folded { get; set; }
	public bool HasActed { get; set; }
	public bool IsAllIn { get; set; }
}

public sealed record PokerHandResult(string[] Winners, Dictionary<string, string> Hands, int PotAmount);
public sealed record PokerGameState(GamePhase Phase, PokerPlayer[] Players, int CurrentPlayerIndex,
	DateTimeOffset StartedAt, string? WinnerName, PokerPhase GamePhase, Card[] CommunityCards, Card[] Deck,
	int Pot, int CurrentBet, int DealerIndex, int BigBlind, PokerHandResult? Result = null)
	: GameState<PokerPlayer>(Phase, Players, CurrentPlayerIndex, StartedAt, WinnerName);

public sealed record HandRank(int Category, int[] Tiebreakers, string Description);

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
		bool flush = cards.All(c => c.Suit == cards[0].Suit);
		IGrouping<int, int>[] groups = values.GroupBy(v => v)
			.OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).ToArray();
		bool wheel = values is [14, 5, 4, 3, 2];
		bool straight = wheel || groups.Length == 5 && values[0] - values[4] == 4;
		int[] straightValues = wheel ? [5, 4, 3, 2, 1] : values;
		int[] tiebreakers = groups.SelectMany(g => g).ToArray();
		int top = groups.FirstOrDefault()?.Count() ?? 1;
		int second = groups.ElementAtOrDefault(1)?.Count() ?? 0;

		if (flush && straight) return new(8, straightValues, straightValues[0] == 14 ? "Royal Flush" : "Straight Flush");
		if (top == 4) return new(7, tiebreakers, "Four of a Kind");
		if (top == 3 && second == 2) return new(6, tiebreakers, "Full House");
		if (flush) return new(5, values, "Flush");
		if (straight) return new(4, straightValues, "Straight");
		if (top == 3) return new(3, tiebreakers, "Three of a Kind");
		if (top == 2 && second == 2) return new(2, tiebreakers, "Two Pair");
		if (top == 2) return new(1, tiebreakers, "One Pair");
		return new(0, values, "High Card");
	}

	public static string DescribeHand(HandRank rank)
	{
		string Label(int index) => rank.Tiebreakers[index] switch
		{
			14 => "A", 13 => "K", 12 => "Q", 11 => "J",
			int value => value.ToString()
		};
		return rank.Category switch
		{
			8 => rank.Description,
			7 => $"Four of a Kind: {Label(0)}",
			6 => $"Full House: {Label(0)} over {Label(3)}",
			5 => $"Flush: {Label(0)}-high",
			4 => $"Straight: {Label(0)}-high",
			3 => $"Three of a Kind: {Label(0)}",
			2 => $"Two Pair: {Label(0)} & {Label(2)}",
			1 => $"Pair: {Label(0)}",
			_ => $"High Card: {Label(0)}"
		};
	}
}
