using api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayFab;
using PlayFab.ClientModels;

namespace GandoGames.Api.Tests;

[TestClass]
[DoNotParallelize]
public sealed class AuthTests
{
	private readonly FakeTransport transport = new();
	private readonly ITransportPlugin original = PluginManager.GetPlugin<ITransportPlugin>(PluginContract.PlayFab_Transport);
	private readonly ITransportPlugin originalCompressed = PluginManager.GetPlugin<ITransportPlugin>(PluginContract.PlayFab_Transport_Decompress);
	private readonly IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
	{
		["PLAYFAB_TITLE_ID"] = "TEST",
		["PLAYFAB_SECRET_KEY"] = "fake"
	}).Build();

	[TestInitialize]
	public void Setup()
	{
		PluginManager.SetPlugin(transport, PluginContract.PlayFab_Transport);
		PluginManager.SetPlugin(transport, PluginContract.PlayFab_Transport_Decompress);
	}

	[TestCleanup]
	public void RestoreTransport()
	{
		PluginManager.SetPlugin(original, PluginContract.PlayFab_Transport);
		PluginManager.SetPlugin(originalCompressed, PluginContract.PlayFab_Transport_Decompress);
	}

	private AuthService Service() => new(new(config), new(), NullLogger<AuthService>.Instance);

	private static async Task ExpectError(Func<Task<AuthResponse>> action, ErrorCode code)
	{
		ApiException error = await Assert.ThrowsExceptionAsync<ApiException>(action);
		Assert.AreEqual(code, error.Code);
		Assert.AreEqual(code.ToString(), error.ToErrorResponse().Error);
	}

	[TestMethod]
	public async Task LoginWithUsernameReturnsProfileAndReadOnlyRole()
	{
		const string registered = """
			{"AccountInfo":{"Username":"test","PrivateInfo":{"Email":"test@example.com"}},
			"PlayerProfile":{"DisplayName":"Test"},"UserData":{"role":{"Value":"admin"},"theme":{"Value":"light"}},
			"UserReadOnlyData":{"role":{"Value":"moderator"}}}
			""";
		transport.Profile = registered;
		AuthResponse login = await Service().LoginAsync(new("test", "password"), default);
		Assert.IsTrue(transport.Requests.Single() is LoginWithPlayFabRequest { Username: "test" }, "Username login");
		Assert.IsTrue(login.SessionTicket == "ticket" && login.Player is
			{ Name: "Test", Type: PlayerType.User, Role: PlayerRole.Moderator, Theme: Theme.Light }, "Profile or role");
	}

	[TestMethod]
	public async Task LoginWithEmailUsesEmailAddress()
	{
		await Service().LoginAsync(new("test@example.com", "password"), default);
		Assert.IsTrue(transport.Requests.Last() is LoginWithEmailAddressRequest { Email: "test@example.com" }, "Email login");
	}

	[TestMethod]
	public async Task LoginRejectsInvalidCredentials()
	{
		transport.Error = PlayFabErrorCode.InvalidUsernameOrPassword;
		await ExpectError(() => Service().LoginAsync(new("test", "wrong"), default), ErrorCode.InvalidCredentials);
	}

	[TestMethod]
	public async Task RegisterCreatesPlayer()
	{
		RegisterRequest registration = new("test", "test@example.com", "password");
		AuthResponse created = await Service().RegisterAsync(registration, default);
		Assert.IsTrue(transport.Requests.Last() is RegisterPlayFabUserRequest { RequireBothUsernameAndEmail: true, DisplayName: "test" }
			&& created.Player is { Username: "test", EntityId: "entity", Role: PlayerRole.None }, "Registration");
	}

	[DataTestMethod]
	[DataRow(PlayFabErrorCode.EmailAddressNotAvailable, ErrorCode.EmailTaken)]
	[DataRow(PlayFabErrorCode.UsernameNotAvailable, ErrorCode.NameTaken)]
	[DataRow(PlayFabErrorCode.InvalidEmailAddress, ErrorCode.InvalidEmail)]
	[DataRow(PlayFabErrorCode.InvalidUsername, ErrorCode.InvalidName)]
	[DataRow(PlayFabErrorCode.InvalidParams, ErrorCode.InvalidData)]
	[DataRow(PlayFabErrorCode.InvalidPassword, ErrorCode.InvalidData)]
	public async Task RegisterMapsPlayFabErrors(PlayFabErrorCode playFabError, ErrorCode expected)
	{
		RegisterRequest registration = new("test", "test@example.com", "password");
		transport.Error = playFabError;
		await ExpectError(() => Service().RegisterAsync(registration, default), expected);
	}

	[DataTestMethod]
	[DataRow("abc", "test@example.com", "password", ErrorCode.InvalidName)]
	[DataRow("bad name", "test@example.com", "password", ErrorCode.InvalidName)]
	[DataRow("test", "", "password", ErrorCode.InvalidEmail)]
	[DataRow("test", "test@example.com", "short", ErrorCode.PasswordTooShort)]
	public async Task RegisterValidatesBeforeCallingPlayFab(string username, string email, string password, ErrorCode expected)
	{
		await ExpectError(() => Service().RegisterAsync(new(username, email, password), default), expected);
		Assert.AreEqual(0, transport.Requests.Count);
	}

	[TestMethod]
	public async Task RejectsMissingCredentialsBeforeCallingPlayFab()
	{
		await ExpectError(() => Service().LoginAsync(new("", "password"), default), ErrorCode.InvalidCredentials);
		await ExpectError(() => Service().GuestLoginAsync(new(" "), default), ErrorCode.InvalidData);
		await ExpectError(() => Service().ProviderLoginAsync(new("", ProviderId.Google), default), ErrorCode.InvalidProviderCredential);
		Assert.AreEqual(0, transport.Requests.Count);
	}

	[TestMethod]
	public async Task GuestLoginRegistersNewGuest()
	{
		transport.NewAccount = true;
		AuthResponse guest = await Service().GuestLoginAsync(new("guest-id"), default);
		Assert.IsTrue(guest.Player is { Name: "GUEST064578", Type: PlayerType.Guest }, "Generated guest profile");
		Assert.IsTrue(transport.Requests is [LoginWithCustomIDRequest { CreateAccount: true },
			PlayFab.AdminModels.UpdateUserTitleDisplayNameRequest { DisplayName: "GUEST064578" },
			PlayFab.ServerModels.GetTitleDataRequest,
			PlayFab.ServerModels.SetTitleDataRequest { Key: "guest_player_ids", Value: "[\"old\",\"ABC\"]" }], "Guest registry");
	}

	[TestMethod]
	public async Task GuestLoginKeepsExistingGuest()
	{
		transport.NewAccount = false;
		await Service().GuestLoginAsync(new("guest-id"), default);
		Assert.IsTrue(transport.Requests.Count == 1, "Existing guest must not be re-registered");
	}

	[TestMethod]
	public async Task GoogleLoginDoesNotCreateAccount()
	{
		transport.Profile = """{"AccountInfo":{"OpenIdInfo":[{"ConnectionId":"google"}]}}""";
		AuthResponse google = await Service().ProviderLoginAsync(new("token", ProviderId.Google), default);
		Assert.IsTrue(google.Player is { Type: PlayerType.User, Providers: [ProviderId.Google] }
			&& transport.Requests.Last() is LoginWithOpenIdConnectRequest { CreateAccount: false, ConnectionId: "google" }, "Google login");
	}

	[TestMethod]
	public async Task GoogleRegistrationAssignsDisplayName()
	{
		transport.NewAccount = true;
		AuthResponse google = await Service().ProviderLoginAsync(new("token", ProviderId.Google, true), default);
		Assert.IsTrue(google.Player.Name == "USER064578" && transport.Requests[^2] is LoginWithOpenIdConnectRequest { CreateAccount: true },
			"Google registration");
	}

	[TestMethod]
	public async Task GoogleLoginRejectsUnknownAccount()
	{
		transport.Error = PlayFabErrorCode.AccountNotFound;
		await ExpectError(() => Service().ProviderLoginAsync(new("token", ProviderId.Google), default),
			ErrorCode.LoginFailed);
	}
}
