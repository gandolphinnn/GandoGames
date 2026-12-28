using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class AliveController(ControllerServices services) : BaseController(services)
{
	[Function(Routes.Alive.Name)]
	public AliveResponse Run(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.Alive.Method, Route = Routes.Alive.Path)]
		HttpRequestData request) => new("alive");
}
