using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class AuthController(ControllerServices services) : BaseController(services)
{
	[Function(Routes.AuthCheck.Name)]
	[AuthRequired]
	public Task<HttpResponseData> Check(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthCheck.Method, Route = Routes.AuthCheck.Path)]
		HttpRequestData request) =>
		ExecuteAsync(request, Endpoints.AuthCheck, _ => Task.FromResult(Player));
}
