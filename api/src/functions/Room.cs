using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class RoomController(ControllerServices services, RoomService rooms) : BaseController(services)
{
	[Function(Routes.RoomsCreate.Name)]
	[AuthRequired]
	public Task<RoomData> Create(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsCreate.Method, Route = Routes.RoomsCreate.Path)]
		HttpRequestData request, [FromBody] RoomCreateRequest body, CancellationToken ct)
	{
		return rooms.CreateAsync(Player, body, ct);
	}

	[Function(Routes.RoomsList.Name)]
	[AuthRequired]
	public Task<RoomData[]> List(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsList.Method, Route = Routes.RoomsList.Path)]
		HttpRequestData request, CancellationToken ct)
	{
		return rooms.ListAsync(Player, ct);
	}

	[Function(Routes.RoomsGet.Name)]
	[AuthRequired]
	public Task<RoomData> Get(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsGet.Method, Route = Routes.RoomsGet.Path)]
		HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.GetAsync(Player, roomId, ct);
	}

	[Function(Routes.RoomsJoin.Name)]
	[AuthRequired]
	public Task<RoomData> Join(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsJoin.Method, Route = Routes.RoomsJoin.Path)]
		HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.JoinAsync(Player, roomId, ct);
	}

	[Function(Routes.RoomsLeave.Name)]
	[AuthRequired]
	public Task<Empty> Leave(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsLeave.Method, Route = Routes.RoomsLeave.Path)]
		HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.LeaveAsync(Player, roomId, ct);
	}

	[Function(Routes.RoomsStart.Name)]
	[AuthRequired]
	public Task<RoomData> Start(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsStart.Method, Route = Routes.RoomsStart.Path)]
		HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.StartAsync(Player, roomId, ct);
	}

	[Function(Routes.RoomsSetAccess.Name)]
	[AuthRequired]
	public Task<RoomData> SetAccess(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsSetAccess.Method, Route = Routes.RoomsSetAccess.Path)]
		HttpRequestData request, string roomId, [FromBody] RoomAccessSetRequest body, CancellationToken ct)
	{
		return rooms.SetAccessAsync(Player, roomId, body, ct);
	}

	[Function(Routes.RoomsInvite.Name)]
	[AuthRequired]
	public Task<Empty> Invite(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsInvite.Method, Route = Routes.RoomsInvite.Path)]
		HttpRequestData request, string roomId, [FromBody] RoomInviteRequest body, CancellationToken ct)
	{
		return rooms.InviteAsync(Player, roomId, body, ct);
	}

	[Function(Routes.RoomsKick.Name)]
	[AuthRequired]
	public Task<RoomData> Kick(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsKick.Method, Route = Routes.RoomsKick.Path)]
		HttpRequestData request, string roomId, string playerId, CancellationToken ct)
	{
		return rooms.KickAsync(Player, roomId, playerId, ct);
	}

	[Function(Routes.RoomsAddBot.Name)]
	[AuthRequired]
	public Task<Empty> AddBot(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsAddBot.Method, Route = Routes.RoomsAddBot.Path)]
		HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.AddBotAsync(Player, roomId, ct);
	}

	[Function(Routes.RoomsDelete.Name)]
	[AuthRequired]
	public Task<Empty> Delete(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.RoomsDelete.Method, Route = Routes.RoomsDelete.Path)]
		HttpRequestData request, string roomId, CancellationToken ct)
	{
		return rooms.DeleteAsync(Player, roomId, ct);
	}
}
