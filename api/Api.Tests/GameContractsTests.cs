using System.Text.Json;
using api;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GandoGames.Api.Tests;

[TestClass]
public sealed class GameContractsTests
{
	private readonly JsonSerializerOptions json = new();

	public GameContractsTests() => ContractJson.Configure(json);

	[TestMethod]
	public void DeckHasUniqueCardsAndDrawsWithoutReplacement()
	{
		Deck deck = new();
		Assert.AreEqual(52, deck.Length);
		Card two = new(Suit.Spades, Rank.Two);
		Assert.AreEqual(two, deck.Draw());
		Card[] rest = deck.Shuffle().Draw(60);
		Assert.AreEqual(51, rest.Distinct().Count());
		Assert.IsFalse(rest.Contains(two));
		Assert.IsNull(deck.Draw());
		Assert.ThrowsException<ArgumentOutOfRangeException>(() => deck.Draw(-1));
		Deck custom = new([two, two, rest[0]]);
		Assert.AreEqual(2, custom.Length);
		CollectionAssert.AreEqual(new[] { two }, custom.Remove([rest[0]]).Draw(1));
	}

	[TestMethod]
	public void AllCardsRoundTripWithStringRanks()
	{
		Deck deck = new();
		foreach (Card card in deck.Draw(52))
		{
			string encoded = JsonSerializer.Serialize(card, json);
			Assert.AreEqual(card, JsonSerializer.Deserialize<Card>(encoded, json));
		}
		Assert.AreEqual("\"10\"", JsonSerializer.Serialize(Rank.Ten, json));
		Card ace = new(Suit.Spades, Rank.Ace);
		Assert.AreEqual("""{"suit":"spades","rank":"A"}""", JsonSerializer.Serialize(ace, json));
	}

	[TestMethod]
	public void MastermindNotesPreserveDiscriminatorsAndExplicitDeletion()
	{
		MastermindNotes notes = new()
		{
			[MastermindColor.Red] = new SafeNote(2),
			[MastermindColor.Blue] = new ExcludedNote()
		};
		string encoded = JsonSerializer.Serialize(notes, json);
		Assert.AreEqual("""{"red":{"status":"safe","position":2},"blue":{"status":"excluded"}}""", encoded);
		MastermindNotes decoded = JsonSerializer.Deserialize<MastermindNotes>(encoded, json)!;
		Assert.AreEqual(notes[MastermindColor.Red], decoded[MastermindColor.Red]);
		MastermindNoteChange change = new(MastermindColor.Red, null);
		Assert.AreEqual("""{"color":"red","note":null}""", JsonSerializer.Serialize(change, json));
	}

	[TestMethod]
	public void PankovRollsStayNumericAndHiddenValuesStayNull()
	{
		PankovTurn turn = new(0, RollValue.Pankov, null, null);
		string encoded = JsonSerializer.Serialize(turn, json);
		Assert.AreEqual("""{"playerIndex":0,"declaration":21,"beatedRoll":null,"actualRoll":null}""", encoded);
		Assert.AreEqual(turn, JsonSerializer.Deserialize<PankovTurn>(encoded, json));
		Assert.ThrowsException<JsonException>(() => JsonSerializer.Deserialize<RollValue>("12", json));
		Assert.AreEqual("\"turn-start\"", JsonSerializer.Serialize(PankovPhase.TurnStart, json));
		Assert.AreEqual("\"pre-flop\"", JsonSerializer.Serialize(PokerPhase.PreFlop, json));
	}

	[TestMethod]
	public void PankovDeclarationsIncludeTiesAndProbabilitiesSumToOne()
	{
		Assert.AreEqual(21, Pankov.GetValidDeclarations(null).Length);
		Assert.AreEqual(-1, Pankov.GetRank(12));
		Assert.AreEqual(20, Pankov.GetRank(21));
		Assert.AreEqual("Pair of 6s", Pankov.FormatValue(RollValue.R66));
		Assert.AreEqual("Pankov!", Pankov.FormatValue(RollValue.Pankov));
		Assert.AreEqual(1d / 3, Pankov.SuccessProbability(RollValue.R66, RollValue.R66), 1e-12);
		foreach (RollValue roll in Enum.GetValues<RollValue>())
		{
			RollValue[] valid = Pankov.GetValidDeclarations(roll);
			Assert.AreEqual(roll, valid[0]);
			Assert.AreEqual(1d, valid.Sum(value => Pankov.SuccessProbability(value, roll)), 1e-12);
		}
	}

	[TestMethod]
	public void BlindsDoubleAtTheMinuteBoundary()
	{
		Assert.AreEqual(20, Poker.BlindForElapsed(5, 299999));
		Assert.AreEqual(40, Poker.BlindForElapsed(5, 300000));
		Assert.AreEqual(80, Poker.BlindForElapsed(5, 600000));
	}

	[DataTestMethod]
	[DataRow("A K Q J 10", true, 8, "ROYAL_FLUSH")]
	[DataRow("A 5 4 3 2", true, 8, "STRAIGHT_FLUSH", "5")]
	[DataRow("K Q J 10 9", true, 8, "STRAIGHT_FLUSH", "K")]
	[DataRow("9 9 9 9 A", false, 7, "FOUR_OF_A_KIND", "9")]
	[DataRow("K K K Q Q 2 7", false, 6, "FULL_HOUSE", "K", "Q")]
	[DataRow("K J 8 5 2", true, 5, "FLUSH", "K")]
	[DataRow("A 5 4 3 2", false, 4, "STRAIGHT", "5")]
	[DataRow("3 3 3 K 2", false, 3, "THREE_OF_A_KIND", "3")]
	[DataRow("K K Q Q 2", false, 2, "TWO_PAIR", "K", "Q")]
	[DataRow("A A K 9 3", false, 1, "PAIR", "A")]
	[DataRow("K 9 7 4 2", false, 0, "HIGH_CARD", "K")]
	public void PokerChoosesBestHand(string ranks, bool flush, int category, string key, string? rank = null, string? secondRank = null)
	{
		Card[] cards = ranks.Split(' ').Select((r, i) => new Card(flush ? Suit.Spades : (Suit)(i % 4),
			JsonSerializer.Deserialize<Rank>($"\"{r}\"", json))).ToArray();
		HandRank hand = Poker.EvaluateHand(cards);
		Assert.AreEqual(category, hand.Category);
		Assert.AreEqual(new PokerCombo("GAME.POKER.COMBO." + key, rank, secondRank), Poker.DescribeHand(hand));
	}
}
