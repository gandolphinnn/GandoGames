using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class ChatController(ControllerServices services, RoomService rooms) : BaseController(services)
{
	[Function(Routes.ChatSend.Name)]
	[AuthRequired]
	public Task<Empty> Send(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.ChatSend.Method, Route = Routes.ChatSend.Path)]
		HttpRequestData request, string roomId, [FromBody] ChatSendRequest body, CancellationToken ct)
	{
		return rooms.SendAsync(Player, roomId, body, ct);
	}
}
