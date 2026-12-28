using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class SignalRController(ControllerServices services) : BaseController(services)
{
	[Function(Routes.SignalrNegotiate.Name)]
	[AuthRequired]
	public Task<NegotiateResponse> Negotiate(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.SignalrNegotiate.Method, Route = Routes.SignalrNegotiate.Path)]
		HttpRequestData request, CancellationToken ct)
	{
		return SignalR.NegotiateAsync(Player.Id, request.Query["userId"], ct);
	}
}
