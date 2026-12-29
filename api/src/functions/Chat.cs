using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class ChatController(ControllerServices services, RoomService rooms) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.ChatSend))]
	[AuthRequired]
	public partial Task<Empty> Send(HttpRequestData request, string roomId, [FromBody] ChatSendRequest body, CancellationToken ct)
	{
		return rooms.SendAsync(Player, roomId, body, ct);
	}
}
