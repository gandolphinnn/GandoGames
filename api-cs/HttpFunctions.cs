using System.Net;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Attributes;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Enums;
using Microsoft.OpenApi.Models;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GandoGames.Api;

public sealed class HttpFunctions(IConfiguration config, ILogger<HttpFunctions> log)
{
    private readonly PlayFabAuth auth = new(config);

    [Function("alive")]
    [OpenApiOperation("alive")]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(AliveResponse))]
    public IActionResult Alive([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "alive")] HttpRequest req)
        => new OkObjectResult(new AliveResponse("alive"));

    [Function("auth_login")]
    [OpenApiOperation("auth_login")]
    [OpenApiRequestBody("application/json", typeof(LoginRequest), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(AuthResponse))]
    [OpenApiResponseWithBody(HttpStatusCode.Unauthorized, "application/json", typeof(ApiError))]
    [OpenApiResponseWithBody(HttpStatusCode.InternalServerError, "application/json", typeof(ApiError))]
    public Task<IActionResult> Login([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/login")] HttpRequest req)
        => Post<LoginRequest, AuthResponse>(req, x => Present(x.Email, x.Password), auth.Login, 401, "Invalid email or password");

    [Function("auth_register")]
    [OpenApiOperation("auth_register")]
    [OpenApiRequestBody("application/json", typeof(RegisterRequest), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(AuthResponse))]
    [OpenApiResponseWithBody(HttpStatusCode.BadRequest, "application/json", typeof(ApiError))]
    [OpenApiResponseWithBody(HttpStatusCode.InternalServerError, "application/json", typeof(ApiError))]
    public Task<IActionResult> Register([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/register")] HttpRequest req)
        => Post<RegisterRequest, AuthResponse>(req, x => Present(x.Email, x.Password, x.Username), auth.Register, 400, "Invalid registration data");

    [Function("auth_guestLogin")]
    [OpenApiOperation("auth_guestLogin")]
    [OpenApiRequestBody("application/json", typeof(GuestLoginRequest), Required = true)]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(AuthResponse))]
    [OpenApiResponseWithBody(HttpStatusCode.Unauthorized, "application/json", typeof(ApiError))]
    [OpenApiResponseWithBody(HttpStatusCode.InternalServerError, "application/json", typeof(ApiError))]
    public Task<IActionResult> Guest([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/guestLogin")] HttpRequest req)
        => Post<GuestLoginRequest, AuthResponse>(req, x => Present(x.CustomId), auth.Guest, 401, "Invalid custom ID");

    [Function("auth_check")]
    [OpenApiOperation("auth_check")]
    [OpenApiSecurity("sessionTicket", SecuritySchemeType.Http, Scheme = OpenApiSecuritySchemeType.Bearer, BearerFormat = "PlayFab session ticket")]
    [OpenApiResponseWithBody(HttpStatusCode.OK, "application/json", typeof(GamePlayer))]
    [OpenApiResponseWithBody(HttpStatusCode.Unauthorized, "application/json", typeof(ApiError))]
    [OpenApiResponseWithBody(HttpStatusCode.InternalServerError, "application/json", typeof(ApiError))]
    public Task<IActionResult> Check([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "auth/check")] HttpRequest req)
    {
        if (!AuthenticationHeaderValue.TryParse(req.Headers.Authorization, out var header)
            || !header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(header.Parameter))
            return Task.FromResult(Error(401, "Session expired"));
        return Execute(() => auth.Check(header.Parameter), 401, "Session expired");
    }

    private static bool Present(params string[] values) => values.All(x => !string.IsNullOrWhiteSpace(x));
    private static IActionResult Error(int status, string message) => new ObjectResult(new ApiError(message)) { StatusCode = status };

    private async Task<IActionResult> Post<T, R>(HttpRequest req, Func<T,bool> valid, Func<T,Task<R>> run, int status, string message)
        where T : class
    {
        T? body;
        try { body = await JsonSerializer.DeserializeAsync<T>(req.Body, JsonSerializerOptions.Web, req.HttpContext.RequestAborted); }
        catch (JsonException) { return Error(status, message); }
        if (body is null || !valid(body)) return Error(status, message);
        return await Execute(() => run(body), status, message);
    }

    private async Task<IActionResult> Execute<T>(Func<Task<T>> run, int status, string message)
    {
        try { return new OkObjectResult(await run()); }
        catch (RejectedRequest) { return Error(status, message); }
        catch (Exception ex)
        {
            log.LogError("PlayFab operation failed ({ExceptionType})", ex.GetType().Name);
            return Error(500, "Internal server error");
        }
    }
}

