using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class SignalRController(ControllerServices services) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.SignalrNegotiate))]
	[AuthRequired]
	public partial Task<NegotiateResponse> Negotiate(HttpRequestData request, CancellationToken ct)
	{
		return SignalR.NegotiateAsync(Player.Id, request.Query["userId"], ct);
	}
}
