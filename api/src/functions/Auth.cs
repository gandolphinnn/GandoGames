using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class AuthController(ControllerServices services) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.AuthLogin))]
	public partial Task<AuthResponse> Login(HttpRequestData request, [FromBody] LoginRequest body, CancellationToken ct)
	{
		return Auth.LoginAsync(body, ct);
	}


	[GandoFunc(nameof(Endpoints.AuthRegister))]
	public partial Task<AuthResponse> Register(HttpRequestData request, [FromBody] RegisterRequest body, CancellationToken ct)
	{
		return Auth.RegisterAsync(body, ct);
	}


	[GandoFunc(nameof(Endpoints.AuthGuestLogin))]
	public partial Task<AuthResponse> GuestLogin(HttpRequestData request, [FromBody] GuestLoginRequest body, CancellationToken ct)
	{
		return Auth.GuestLoginAsync(body, ct);
	}


	[GandoFunc(nameof(Endpoints.AuthProviderLogin))]
	public partial Task<AuthResponse> ProviderLogin(HttpRequestData request, [FromBody] ProviderLoginRequest body, CancellationToken ct)
	{
		return Auth.ProviderLoginAsync(body, ct);
	}


	[GandoFunc(nameof(Endpoints.AuthCheck))]
	[AuthRequired]
	public partial Player Check(HttpRequestData request)
	{
		return Player;
	}

}
