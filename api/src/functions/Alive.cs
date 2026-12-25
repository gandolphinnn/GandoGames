using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class AliveController(ControllerServices services) : BaseController(services)
{
	[Function(Routes.Alive.Name)]
	[PublicEndpoint]
	public Task<HttpResponseData> Run(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.Alive.Method, Route = Routes.Alive.Path)]
		HttpRequestData request) =>
		ExecuteAsync(request, Endpoints.Alive, _ => Task.FromResult(new AliveResponse("alive")));
}
