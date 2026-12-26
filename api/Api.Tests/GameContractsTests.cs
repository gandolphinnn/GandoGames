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
	[DataRow("AKQJT", true, 8, "Royal Flush")]
	[DataRow("A5432", true, 8, "Straight Flush")]
	[DataRow("9999A", false, 7, "Four of a Kind: 9")]
	[DataRow("KKKQQ27", false, 6, "Full House: K over Q")]
	[DataRow("KJ852", true, 5, "Flush: K-high")]
	[DataRow("A5432", false, 4, "Straight: 5-high")]
	[DataRow("333K2", false, 3, "Three of a Kind: 3")]
	[DataRow("KKQQ2", false, 2, "Two Pair: K & Q")]
	[DataRow("AAK93", false, 1, "Pair: A")]
	[DataRow("K9742", false, 0, "High Card: K")]
	public void PokerChoosesBestHand(string ranks, bool flush, int category, string description)
	{
		Card[] cards = ranks.Select((r, i) => new Card(flush ? Suit.Spades : (Suit)(i % 4),
			(Rank)("23456789TJQKA".IndexOf(r) + 2))).ToArray();
		HandRank hand = Poker.EvaluateHand(cards);
		Assert.AreEqual(category, hand.Category);
		Assert.AreEqual(description, Poker.DescribeHand(hand));
	}
}
