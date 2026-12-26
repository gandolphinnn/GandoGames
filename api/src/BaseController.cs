using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace api;

[AttributeUsage(AttributeTargets.Method)]
public sealed class AuthRequiredAttribute(params PlayerRole[] roles) : Attribute
{
	public bool Allows(PlayerRole role) => roles.Length == 0 || role == PlayerRole.Admin || roles.Contains(role);
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class PublicEndpointAttribute : Attribute;

public sealed class ControllerServices(AuthService auth, PlayerContext context, SignalRService signalR, ILoggerFactory logs)
{
	public AuthService Auth => auth;
	public PlayerContext Context => context;
	public SignalRService SignalR => signalR;
	public ILoggerFactory Logs => logs;
}

public abstract class BaseController(ControllerServices services)
{
	protected Player Player => services.Context.Current ?? throw new InvalidOperationException("No authenticated player");
	protected AuthService Auth => services.Auth;
	protected SignalRService SignalR => services.SignalR;
	protected ILogger Log => services.Logs.CreateLogger(GetType());

	protected Task<HttpResponseData> ExecuteAsync<T>(HttpRequestData request, Endpoint<Empty, T> endpoint,
		Func<CancellationToken, Task<T>> handler, [CallerMemberName] string action = "") =>
		ExecuteAsync(request, endpoint, (_, ct) => handler(ct), action);

	protected async Task<HttpResponseData> ExecuteAsync<TRequest, TResponse, TQuery>(
		HttpRequestData request, Endpoint<TRequest, TResponse, TQuery> endpoint,
		Func<TRequest, CancellationToken, Task<TResponse>> handler, [CallerMemberName] string action = "", string invalidBodyCode = "InvalidParameters")
	{
		CancellationToken ct = request.FunctionContext.CancellationToken;
		async Task<HttpResponseData> Error(HttpStatusCode status, string code)
		{
			HttpResponseData response = request.CreateResponse(status);
			await response.WriteAsJsonAsync(new ErrorResponse(code), ct);
			return response;
		}

		try
		{
			MethodInfo method = GetType().GetMethod(action) ?? throw new MissingMethodException(action);
			AuthRequiredAttribute? auth = method.GetCustomAttribute<AuthRequiredAttribute>();
			if (auth != null)
			{
				Player? player = await Auth.AuthenticateAsync(request, ct);
				if (player == null) return await Error(HttpStatusCode.Unauthorized, "SessionExpired");
				if (!auth.Allows(player.Role)) return await Error(HttpStatusCode.Forbidden, "Unauthorized");
			}
			else if (!method.IsDefined(typeof(PublicEndpointAttribute)))
				throw new InvalidOperationException("Missing access policy");

			TRequest body;
			if (typeof(TRequest) == typeof(Empty))
				body = (TRequest)(object)new Empty();
			else
			{
				try
				{
					body = await request.ReadFromJsonAsync<TRequest>(ct) ?? throw new System.Text.Json.JsonException();
				}
				catch (Exception ex) when (ex.GetBaseException() is System.Text.Json.JsonException)
				{
					return await Error(HttpStatusCode.BadRequest, invalidBodyCode);
				}
			}

			TResponse? result = await handler(body, ct);
			HttpResponseData response = request.CreateResponse(HttpStatusCode.OK);
			if (typeof(TResponse) != typeof(Empty)) await response.WriteAsJsonAsync(result, ct);
			return response;
		}
		catch (ApiException ex)
		{
			return await Error(ex.Status, ex.Code);
		}
		catch (Exception ex) when (!ct.IsCancellationRequested)
		{
			Log.LogError(ex, "Failed to execute {Endpoint}", endpoint.Name);
			return await Error(HttpStatusCode.InternalServerError, "InternalServerError");
		}
	}
}
