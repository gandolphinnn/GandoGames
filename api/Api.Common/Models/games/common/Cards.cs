using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

namespace Api.Common;

public enum Suit { Spades, Hearts, Diamonds, Clubs }
public enum Rank
{
	[JsonStringEnumMemberName("2")] Two = 2,
	[JsonStringEnumMemberName("3")] Three = 3,
	[JsonStringEnumMemberName("4")] Four = 4,
	[JsonStringEnumMemberName("5")] Five = 5,
	[JsonStringEnumMemberName("6")] Six = 6,
	[JsonStringEnumMemberName("7")] Seven = 7,
	[JsonStringEnumMemberName("8")] Eight = 8,
	[JsonStringEnumMemberName("9")] Nine = 9,
	[JsonStringEnumMemberName("10")] Ten = 10,
	[JsonStringEnumMemberName("J")] Jack = 11,
	[JsonStringEnumMemberName("Q")] Queen = 12,
	[JsonStringEnumMemberName("K")] King = 13,
	[JsonStringEnumMemberName("A")] Ace = 14,
}

public sealed record Card(Suit Suit, Rank Rank);

internal sealed class Deck(IEnumerable<Card>? initial = null)
{
	private readonly List<Card> cards = initial?.Distinct().ToList() ?? (
		from Suit suit in Enum.GetValues<Suit>()
		from Rank rank in Enum.GetValues<Rank>()
		select new Card(suit, rank)
	).ToList();

	public int Length => cards.Count;

	public Deck Shuffle()
	{
		RandomNumberGenerator.Shuffle(CollectionsMarshal.AsSpan(cards));
		return this;
	}

	public Deck Remove(IEnumerable<Card> removed)
	{
		HashSet<Card> excluded = new(removed);
		cards.RemoveAll(excluded.Contains);
		return this;
	}

	public Card? Draw() => Draw(1).FirstOrDefault();

	public Card[] Draw(int amount)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(amount);
		int count = Math.Min(amount, cards.Count);
		Card[] drawn = cards.GetRange(0, count).ToArray();
		cards.RemoveRange(0, count);
		return drawn;
	}
}
