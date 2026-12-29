namespace Api.Common;

public interface IGameEvents
{
	Task GroupAsync(string roomId, string userId, bool join, CancellationToken ct);
	Task RoomAsync(RoomData room, CancellationToken ct);
	Task DeletedAsync(string id, CancellationToken ct);
	Task ChatAsync(string roomId, ChatMessage message, CancellationToken ct);
	Task InviteAsync(string id, RoomData room, CancellationToken ct);
	Task RequestAsync(string id, Friend from, CancellationToken ct);
	Task FriendsChangedAsync(string id, CancellationToken ct);
	Task StateAsync(string id, string? roomId, IGameState state, CancellationToken ct);
}
