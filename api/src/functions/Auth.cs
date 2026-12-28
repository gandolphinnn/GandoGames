using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class AuthController(ControllerServices services) : BaseController(services)
{
	[Function(Routes.AuthLogin.Name)]
	public Task<AuthResponse> Login(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthLogin.Method, Route = Routes.AuthLogin.Path)]
		HttpRequestData request, [FromBody] LoginRequest body, CancellationToken ct)
	{
		return Auth.LoginAsync(body, ct);
	}


	[Function(Routes.AuthRegister.Name)]
	public Task<AuthResponse> Register(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthRegister.Method, Route = Routes.AuthRegister.Path)]
		HttpRequestData request, [FromBody] RegisterRequest body, CancellationToken ct)
	{
		return Auth.RegisterAsync(body, ct);
	}


	[Function(Routes.AuthGuestLogin.Name)]
	public Task<AuthResponse> GuestLogin(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthGuestLogin.Method, Route = Routes.AuthGuestLogin.Path)]
		HttpRequestData request, [FromBody] GuestLoginRequest body, CancellationToken ct)
	{
		return Auth.GuestLoginAsync(body, ct);
	}


	[Function(Routes.AuthProviderLogin.Name)]
	public Task<AuthResponse> ProviderLogin(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthProviderLogin.Method, Route = Routes.AuthProviderLogin.Path)]
		HttpRequestData request, [FromBody] ProviderLoginRequest body, CancellationToken ct)
	{
		return Auth.ProviderLoginAsync(body, ct);
	}


	[Function(Routes.AuthCheck.Name)]
	[AuthRequired]
	public Player Check(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthCheck.Method, Route = Routes.AuthCheck.Path)]
		HttpRequestData request)
	{
		return Player;
	}

}
