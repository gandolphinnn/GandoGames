using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class RoomController(ControllerServices services, RoomService rooms) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.RoomsCreate))]
	[AuthRequired]
	public partial Task<RoomData> Create(HttpRequestData request, [FromBody] RoomCreateRequest body, CancellationToken ct)
	{
		return rooms.CreateAsync(Player, body, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsList))]
	[AuthRequired]
	public partial Task<RoomData[]> List(HttpRequestData request, CancellationToken ct)
	{
		return rooms.ListAsync(Player, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsGet))]
	[AuthRequired]
	public partial Task<RoomData> Get(HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.GetAsync(Player, roomId, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsJoin))]
	[AuthRequired]
	public partial Task<RoomData> Join(HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.JoinAsync(Player, roomId, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsLeave))]
	[AuthRequired]
	public partial Task<Empty> Leave(HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.LeaveAsync(Player, roomId, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsStart))]
	[AuthRequired]
	public partial Task<RoomData> Start(HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.StartAsync(Player, roomId, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsSetAccess))]
	[AuthRequired]
	public partial Task<RoomData> SetAccess(HttpRequestData request, string roomId, [FromBody] RoomAccessSetRequest body, CancellationToken ct)
	{
		return rooms.SetAccessAsync(Player, roomId, body, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsInvite))]
	[AuthRequired]
	public partial Task<Empty> Invite(HttpRequestData request, string roomId, [FromBody] RoomInviteRequest body, CancellationToken ct)
	{
		return rooms.InviteAsync(Player, roomId, body, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsKick))]
	[AuthRequired]
	public partial Task<RoomData> Kick(HttpRequestData request, string roomId, string playerId, CancellationToken ct)
	{
		return rooms.KickAsync(Player, roomId, playerId, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsAddBot))]
	[AuthRequired]
	public partial Task<Empty> AddBot(HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.AddBotAsync(Player, roomId, ct);
	}

	[GandoFunc(nameof(Endpoints.RoomsDelete))]
	[AuthRequired]
	public partial Task<Empty> Delete(HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.DeleteAsync(Player, roomId, ct);
	}
}
