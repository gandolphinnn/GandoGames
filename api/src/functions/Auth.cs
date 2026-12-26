using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class AuthController(ControllerServices services) : BaseController(services)
{
	[Function(Routes.AuthLogin.Name)]
	[PublicEndpoint]
	public Task<HttpResponseData> Login(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthLogin.Method, Route = Routes.AuthLogin.Path)]
		HttpRequestData request) =>
		ExecuteAsync(request, Endpoints.AuthLogin, Auth.LoginAsync);

	[Function(Routes.AuthRegister.Name)]
	[PublicEndpoint]
	public Task<HttpResponseData> Register(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthRegister.Method, Route = Routes.AuthRegister.Path)]
		HttpRequestData request) =>
		ExecuteAsync(request, Endpoints.AuthRegister, Auth.RegisterAsync);

	[Function(Routes.AuthGuestLogin.Name)]
	[PublicEndpoint]
	public Task<HttpResponseData> GuestLogin(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthGuestLogin.Method, Route = Routes.AuthGuestLogin.Path)]
		HttpRequestData request) =>
		ExecuteAsync(request, Endpoints.AuthGuestLogin, Auth.GuestLoginAsync);

	[Function(Routes.AuthProviderLogin.Name)]
	[PublicEndpoint]
	public Task<HttpResponseData> ProviderLogin(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthProviderLogin.Method, Route = Routes.AuthProviderLogin.Path)]
		HttpRequestData request) =>
		ExecuteAsync(request, Endpoints.AuthProviderLogin, Auth.ProviderLoginAsync, invalidBodyCode: "InvalidProviderCredential");

	[Function(Routes.AuthCheck.Name)]
	[AuthRequired]
	public Task<HttpResponseData> Check(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.AuthCheck.Method, Route = Routes.AuthCheck.Path)]
		HttpRequestData request) =>
		ExecuteAsync(request, Endpoints.AuthCheck, _ => Task.FromResult(Player));
}
