namespace api;

/// <summary>Positional arguments delivered to clients by the game hub.</summary>
[TypeScriptEvents]
internal interface ISignalREvents
{
	void RoomUpsert(RoomData room);
	void RoomDeleted(string roomId);
	void GameStateUpdated(string roomId, GameState<GamePlayer> state);
	void ChatMessage(string roomId, ChatMessage message);
	void RoomInvite(string roomId, GameId gameId);
	void FriendRequest(Friend from);
	void FriendsChanged();
}
