using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

// Preflight requests have no session ticket. Program.cs applies the same CORS policy to every response.
public sealed class CorsController(ControllerServices services) : BaseController(services)
{
	[Function("cors_preflight")]
	[PublicEndpoint]
	public HttpResponseData Preflight(
		[HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "{*path}")] HttpRequestData request) =>
		request.CreateResponse(HttpStatusCode.NoContent);
}
