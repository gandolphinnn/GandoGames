using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace api;
public abstract class BaseController(ILoggerFactory loggerFactory)
{
	private readonly ILogger Log = loggerFactory.CreateLogger<Alive>();
}
