using System.Text.Json;
using api;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GandoGames.Api.Tests;

[TestClass]
public sealed class GameEngineTests
{
	internal static Player User(string id) => new()
	{
		Id = id, EntityId = $"entity-{id}", Name = id, Type = PlayerType.User, Email = "private@example.org"
	};

	[TestMethod]
	public void PokerConcealsCardsAndAwardsFoldedPotOnce()
	{
		PokerGameState state = PokerGame.Start([User("a"), User("b")]);
		Assert.AreEqual(30, state.Pot);
		PokerGameState view = PokerGame.View(state, "a");
		Assert.AreEqual(0, view.Deck.Length);
		Assert.AreEqual(2, view.Players[0].Cards.Length);
		Assert.AreEqual(0, view.Players[1].Cards.Length);
		Assert.AreEqual(2, state.Players[1].Cards.Length);
		state = PokerGame.Apply(state, "b", "fold", default);
		Assert.AreEqual(PokerPhase.Showdown, state.GamePhase);
		Assert.AreEqual(0, PokerGame.View(state, "b").Players[0].Cards.Length);
		CollectionAssert.AreEqual(new[] { "a" }, state.Result!.Winners);
		state = PokerGame.Apply(state, "a", "next-hand", default);
		Assert.AreEqual(PokerPhase.PreFlop, state.GamePhase);
		Assert.AreEqual(600, state.Pot + state.Players.Sum(p => p.Chips));
		Assert.AreEqual(1, state.DealerIndex);
	}

	[TestMethod]
	public void PokerComboIsPrivateAndUpdatesWithTheBoard()
	{
		PokerGameState state = PokerGame.Start([User("a"), User("b")]);
		state.Players[0].Cards = [new(Suit.Hearts, Rank.Ten), new(Suit.Hearts, Rank.Ace)];
		Assert.AreEqual(new PokerCombo("GAME.POKER.COMBO.HIGH_CARD", "A"), PokerGame.View(state, "a").Players[0].Combo);
		state = state with { GamePhase = PokerPhase.Flop, CommunityCards = [
			new(Suit.Clubs, Rank.Ten), new(Suit.Spades, Rank.Five), new(Suit.Diamonds, Rank.Two)] };
		Assert.AreEqual(new PokerCombo("GAME.POKER.COMBO.PAIR", "10"), PokerGame.View(state, "a").Players[0].Combo);
		Assert.IsNull(PokerGame.View(state, "b").Players[0].Combo);
		state.Players[0].Folded = true;
		Assert.IsNull(PokerGame.View(state, "a").Players[0].Combo);
	}

	[TestMethod]
	public void PokerAllInRevealsOnlyContenders()
	{
		PokerGameState state = PokerGame.Start([User("a"), User("b"), User("c")]);
		state = PokerGame.Apply(state, "a", "fold", default);
		state = PokerGame.Apply(state, "b", "all-in", default);
		Assert.AreEqual(300, state.CurrentBet);
		state = PokerGame.Apply(state, "c", "call", default);
		Assert.AreEqual(PokerPhase.Showdown, state.GamePhase);
		Assert.AreEqual(5, state.CommunityCards.Length);
		Assert.AreEqual(600, state.Result!.PotAmount);
		CollectionAssert.AreEqual(new[] { false, true, true }, PokerGame.View(state, "c").Players.Select(p => p.Combo != null).ToArray());
		CollectionAssert.AreEqual(new[] { 0, 2, 2 }, PokerGame.View(state, "c").Players.Select(p => p.Cards.Length).ToArray());
	}

	[TestMethod]
	public void PokerAdvancesStreetsAndReindexesAfterDeparture()
	{
		PokerGameState state = PokerGame.Start([User("a"), User("b"), User("c")]);
		state = PokerGame.Remove(state, "a");
		Assert.AreEqual("b", state.Players[state.CurrentPlayerIndex].Id);
		state = PokerGame.Apply(state, "b", "call", default);
		state = PokerGame.Apply(state, "c", "check", default);
		Assert.AreEqual(PokerPhase.Flop, state.GamePhase);
		Assert.AreEqual(3, state.CommunityCards.Length);
	}

	[TestMethod]
	public void PankovConcealsBothRollsAndAppliesStreakPenalty()
	{
		PankovGameState state = PankovGame.Start([User("a"), User("b")]) with { CurrentPlayerIndex = 0 };
		Assert.AreSame(state, PankovGame.Apply(state, "b", "roll", default));
		state = PankovGame.Apply(state, "a", "roll", default);
		Assert.IsNull(PankovGame.View(state, "b").CurrentRoll);
		Assert.IsNotNull(PankovGame.View(state, "a").CurrentRoll);
		state = state with { CurrentRoll = RollValue.Pankov, PankovStreak = 2 };
		state = PankovGame.Apply(state, "a", "declare", JsonSerializer.SerializeToElement(new { declaration = 21 }));
		Assert.IsNull(PankovGame.View(state, "a").PreviousTurn!.ActualRoll);
		state = PankovGame.Apply(state, "b", "challenge", default);
		Assert.AreEqual(3, state.RevealResult!.LivesLost);
		Assert.AreEqual(5, state.Players[1].Lives);
		state = PankovGame.Apply(state, "b", "continue", default);
		Assert.AreEqual(PankovPhase.TurnStart, state.GamePhase);
		Assert.AreEqual(0, state.PankovStreak);
	}

	[TestMethod]
	public void PankovReindexesAndFinishesWhenOnlyOnePlayerIsAlive()
	{
		PankovGameState state = PankovGame.Start([User("a"), User("b"), User("c")]) with
		{
			PreviousTurn = new(1, RollValue.Pankov, null, RollValue.R31), CurrentPlayerIndex = 2
		};
		state = PankovGame.Remove(state, "a");
		Assert.AreEqual(0, state.PreviousTurn!.PlayerIndex);
		state.Players[0].Lives = 1;
		state = PankovGame.Apply(state, "c", "challenge", default);
		state = PankovGame.Apply(state, "c", "continue", default);
		Assert.AreEqual(PankovPhase.GameOver, state.GamePhase);
		Assert.AreEqual("c", state.WinnerName);
	}

	[TestMethod]
	public void MastermindPersistsNotesAndRevealsSecretOnlyWhenFinished()
	{
		Player player = User("a");
		MastermindGame game = MastermindGame.Load(null, player);
		game.Apply(new(GameId.Mastermind, null, "setNote", new { color = "red", note = new { position = 1, status = "safe" } }));
		game.Apply(new(GameId.Mastermind, null, "setNote", new { color = "blue", note = new { position = 1, status = "safe" } }));
		string stored = game.Serialize();
		game = MastermindGame.Load(stored, player);
		Assert.AreEqual(1, game.View().Notes!.Count);
		Assert.AreEqual(new SafeNote(1), game.View().Notes![MastermindColor.Red]);
		Assert.IsNull(game.View().Solution);
		Assert.IsFalse(stored.Contains("private@example.org"));
		using JsonDocument doc = JsonDocument.Parse(stored);
		string[] code = doc.RootElement.GetProperty("secret").Deserialize<string[]>()!;
		Assert.AreEqual(4, code.Distinct().Count());
		game.Apply(new(GameId.Mastermind, null, "guess", code.Reverse().ToArray()));
		Assert.AreEqual(new MastermindResult(0, 4), game.View().Turns.Single().Result);
		game.Apply(new(GameId.Mastermind, null, "guess", code));
		Assert.AreEqual(GamePhase.Ended, game.View().Phase);
		Assert.AreEqual("a", game.View().WinnerName);
		Assert.IsNotNull(game.View().Solution);
	}

	[TestMethod]
	public void MastermindEndsAfterNineFailedAttempts()
	{
		MastermindGame game = MastermindGame.Load(null, User("a"));
		using JsonDocument doc = JsonDocument.Parse(game.Serialize());
		string[] wrong = doc.RootElement.GetProperty("secret").Deserialize<string[]>()!.Reverse().ToArray();
		for (int i = 0; i < 10; i++) game.Apply(new(GameId.Mastermind, null, "guess", wrong));
		Assert.AreEqual(9, game.View().Turns.Length);
		Assert.AreEqual(GamePhase.Ended, game.View().Phase);
		Assert.IsNull(game.View().WinnerName);
	}

	[TestMethod]
	public void ContractsPreserveConcreteGameFieldsAndRequireGameId()
	{
		JsonSerializerOptions json = new();
		ContractJson.Configure(json);
		Assert.ThrowsException<JsonException>(() => JsonSerializer.Deserialize<GameActionRequest>("{}", json));
		GameActionRequest body = JsonSerializer.Deserialize<GameActionRequest>(
			"""{"gameId":"poker","action":"fold","data":null,"roomId":"A"}""", json)!;
		Assert.AreEqual(GameId.Poker, body.GameId);
		IGameState view = PokerGame.View(PokerGame.Start([User("a"), User("b")]), "a");
		string payload = JsonSerializer.Serialize(view, json);
		StringAssert.Contains(payload, "\"gamePhase\":\"pre-flop\"");
		StringAssert.Contains(payload, "\"deck\":[]");
		Assert.AreEqual(2, JsonSerializer.Deserialize<PokerGameState>(payload, json)!.Players[0].Cards.Length);
		Assert.AreEqual("""{"error":"NotInRoom"}""", JsonSerializer.Serialize(new ErrorResponse(ErrorCode.NotInRoom), json));
	}
}
