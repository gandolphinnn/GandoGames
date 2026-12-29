using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class AliveController(ControllerServices services) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.Alive))]
	public partial AliveResponse Run(HttpRequestData request) => new("alive");
}
