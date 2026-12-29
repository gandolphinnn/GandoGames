using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class ModeratorController(ControllerServices services, RoomService rooms) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.ModeratorRoomsList))]
	[AuthRequired(PlayerRole.Moderator)]
	public partial Task<ModeratorRoomsListResponse> ListRooms(HttpRequestData request, CancellationToken ct)
	{
		return rooms.ListRoomsAsync(ct);
	}

	[GandoFunc(nameof(Endpoints.ModeratorRoomsDelete))]
	[AuthRequired(PlayerRole.Moderator)]
	public partial Task<ModeratorRoomsListResponse> DeleteRoom(HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.DeleteRoomAsync(roomId, ct);
	}

	[GandoFunc(nameof(Endpoints.ModeratorRoomsGame_delete))]
	[AuthRequired(PlayerRole.Moderator)]
	public partial Task<ModeratorRoomsListResponse> DeleteGame(HttpRequestData request, string roomId, [FromBody] ModeratorGameDeleteRequest body, CancellationToken ct)
	{
		return rooms.DeleteGameAsync(roomId, body, ct);
	}
}
