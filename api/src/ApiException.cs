using System.Net;

namespace api;

public sealed class ApiException(HttpStatusCode status, string code) : Exception(code)
{
	public HttpStatusCode Status { get; } = status;
	public string Code { get; } = code;
}
