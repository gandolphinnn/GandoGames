using System.Net;
using System.Reflection;
using System.Text.Json;
using Microsoft.Azure.Functions.Worker.Context.Features;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace api;

internal sealed class HttpMiddleware(ILogger<HttpMiddleware> log) : IFunctionsWorkerMiddleware
{
	private sealed record Policy(AuthRequiredAttribute? Auth, int? BodyIndex);

	private static readonly Dictionary<string, Policy> Actions = typeof(BaseController).Assembly
		.GetTypes()
		.Where(t => t.IsSubclassOf(typeof(BaseController)))
		.SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
		.Where(m => m.IsDefined(typeof(FunctionAttribute)))
		.ToDictionary(m => m.GetCustomAttribute<FunctionAttribute>()!.Name, m => new Policy(
			m.GetCustomAttribute<AuthRequiredAttribute>(),
			m.GetParameters().SingleOrDefault(p => p.IsDefined(typeof(FromBodyAttribute)))?.Position));

	public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
	{
		HttpRequestData? request = await context.GetHttpRequestDataAsync();
		if (request == null)
		{
			await next(context);
			return;
		}

		string functionName = context.FunctionDefinition.Name;
		CancellationToken ct = context.CancellationToken;

		async Task Respond(HttpStatusCode status, object? body)
		{
			HttpResponseData response = request.CreateResponse(status);
			if (body is not Empty) await response.WriteAsJsonAsync(body, ct);
			context.GetInvocationResult().Value = response;
		}

		try
		{
			Policy policy = Actions[functionName];
			AuthRequiredAttribute? auth = policy.Auth;

			await Authenticate(context, request, auth, ct);

			if (policy.BodyIndex is int index)
			{
				// The worker caches bound parameters for the executor. Validate before invoking the action.
				IFunctionInputBindingFeature binding = context.Features.Get<IFunctionInputBindingFeature>()
					?? throw new InvalidOperationException("Missing input binding feature.");
				try
				{
					FunctionInputBindingResult inputs = await binding.BindFunctionInputAsync(context);
					if (inputs.Values[index] == null) throw new JsonException();
				}
				catch (Exception ex) when (ex is FunctionInputConverterException || ex.GetBaseException() is JsonException or NotSupportedException)
				{
					ErrorCode code = (ex.GetBaseException() as JsonException)?.Path switch
					{
						"$.icon" when functionName == Routes.ProfileUpdate.Name => ErrorCode.InvalidIcon,
						"$.language" when functionName == Routes.ProfileUpdate.Name => ErrorCode.InvalidLanguage,
						_ => ErrorCode.InvalidData
					};
					throw new ApiException(code);
				}
			}

			await next(context);
			InvocationResult result = context.GetInvocationResult();
			if (result.Value is not HttpResponseData)
				await Respond(HttpStatusCode.OK, result.Value);
		}
		catch (ApiException ex)
		{
			log.LogError(ex, "Failed to execute {Endpoint}", functionName);
			await Respond(ex.Status, new ErrorResponse(ex.Code));
		}
		catch (Exception ex) when (!ct.IsCancellationRequested)
		{
			log.LogError(ex, "Failed to execute {Endpoint}", functionName);
			ApiException error = new(ErrorCode.InternalServerError);
			await Respond(error.Status, new ErrorResponse(error.Code));
		}
	}

	private static async Task Authenticate(FunctionContext context, HttpRequestData request, AuthRequiredAttribute? auth, CancellationToken ct)
	{
		if (auth == null) return;

		AuthService service = context.InstanceServices.GetRequiredService<AuthService>();
		Player? player = await service.AuthenticateAsync(request, ct)
			?? throw new ApiException(ErrorCode.SessionExpired);
		if (!auth.Allows(player.Role)) throw new ApiException(ErrorCode.Forbidden);
	}
}
