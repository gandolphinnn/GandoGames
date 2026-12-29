using System.Text.Json.Serialization;

namespace Api.Common;

[JsonDerivedType(typeof(PankovGameState))]
[JsonDerivedType(typeof(PokerGameState))]
[JsonDerivedType(typeof(MastermindGameState))]
public interface IGameState
{
	GamePhase Phase { get; }
	GamePlayer[] Players { get; }
	int CurrentPlayerIndex { get; }
	DateTimeOffset StartedAt { get; }
	string? WinnerName { get; }
}

public enum GameId { Pankov, Poker, Mastermind }
public enum GamePhase { Waiting, Playing, Ended }
public enum RoomAccessPolicy { Public, Link, Closed }
public record GameRequest([property: JsonRequired] GameId GameId, string? RoomId);
public sealed record GameActionRequest(GameId GameId, string? RoomId, string Action, object Data)
	: GameRequest(GameId, RoomId);
public record GameData<TPlayer>(GamePhase Phase, TPlayer[] Players) where TPlayer : GamePlayer;
public record GameState<TPlayer>(GamePhase Phase, TPlayer[] Players, int CurrentPlayerIndex,
	DateTimeOffset StartedAt, string? WinnerName) : GameData<TPlayer>(Phase, Players), IGameState where TPlayer : GamePlayer
{
	GamePlayer[] IGameState.Players => Players;
}
public sealed record ModeratorGameState(GamePhase Phase, GamePlayer[] Players, int CurrentPlayerIndex,
	DateTimeOffset StartedAt, string? WinnerName, string RoomId, GameId GameId)
	: GameState<GamePlayer>(Phase, Players, CurrentPlayerIndex, StartedAt, WinnerName);
public sealed record ModeratorRoomsListResponse(RoomData[] Rooms, ModeratorGameState[] Games);
public sealed record ModeratorGameDeleteRequest([property: JsonRequired] GameId GameId);
public sealed record ChatMessage(string PlayerId, string PlayerName, string Text, DateTimeOffset Timestamp);
public sealed record ChatSendRequest(string Text);
public sealed record RoomData(GamePhase Phase, GamePlayer[] Players, string Id, string HostId,
	RoomAccessPolicy Access, GameId GameId, string[] KickedPlayers, ChatMessage[] Chat, DateTimeOffset LastUpdate)
	: GameData<GamePlayer>(Phase, Players);
public sealed record RoomCreateRequest([property: JsonRequired] GameId Game);
public sealed record RoomAccessSetRequest([property: JsonRequired] RoomAccessPolicy Access);
public sealed record RoomInviteRequest(string FriendId);
public sealed record Friend(string Id, string Name, IconType Icon);
public sealed record FriendsListResponse(Friend[] Friends, Friend[] Incoming, Friend[] Outgoing);
public sealed record NegotiateResponse(string Url, string AccessToken);
public sealed record NegotiateQuery(string UserId);

public enum GameCategory { Single, Room }
public sealed record GameConfig(int MinPlayers, int MaxPlayers, bool SupportsBots, GameCategory Category);

public static class GameOptions
{
	/// <summary>The time interval, elapsed since the last update, beyond which a room no longer appears in the list of rooms</summary>
	public static readonly TimeSpan RoomTimeFilter = TimeSpan.FromHours(4);
	public static readonly IReadOnlyDictionary<GameId, GameConfig> GAMES_CONFIG =
		new Dictionary<GameId, GameConfig>
		{
			[GameId.Pankov] = new(2, 6, true, GameCategory.Room),
			[GameId.Poker] = new(2, 8, false, GameCategory.Room),
			[GameId.Mastermind] = new(1, 1, false, GameCategory.Single)
		}.AsReadOnly();
}
