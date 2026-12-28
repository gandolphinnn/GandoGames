using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class ModeratorController(ControllerServices services, RoomService rooms) : BaseController(services)
{
	[Function(Routes.ModeratorRoomsList.Name)]
	[AuthRequired(PlayerRole.Moderator)]
	public Task<ModeratorRoomsListResponse> ListRooms(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.ModeratorRoomsList.Method, Route = Routes.ModeratorRoomsList.Path)]
		HttpRequestData request, CancellationToken ct)
	{
		return rooms.ListRoomsAsync(ct);
	}

	[Function(Routes.ModeratorRoomsDelete.Name)]
	[AuthRequired(PlayerRole.Moderator)]
	public Task<ModeratorRoomsListResponse> DeleteRoom(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.ModeratorRoomsDelete.Method, Route = Routes.ModeratorRoomsDelete.Path)]
		HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.DeleteRoomAsync(roomId, ct);
	}

	[Function(Routes.ModeratorRoomsGame_delete.Name)]
	[AuthRequired(PlayerRole.Moderator)]
	public Task<ModeratorRoomsListResponse> DeleteGame(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.ModeratorRoomsGame_delete.Method, Route = Routes.ModeratorRoomsGame_delete.Path)]
		HttpRequestData request, string roomId, [FromBody] ModeratorGameDeleteRequest body, CancellationToken ct)
	{
		return rooms.DeleteGameAsync(roomId, body, ct);
	}
}
