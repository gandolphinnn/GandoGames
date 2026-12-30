using Api.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayFab;
using PlayFab.ClientModels;

namespace Api.Tests;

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

	private AuthService Service() => new(new(config, NullLogger<PlayFabDbContext>.Instance));

	private static async Task ExpectError(Func<Task<AuthResponse>> action, ErrorCode code)
	{
		ApiException error = await Assert.ThrowsExceptionAsync<ApiException>(action);
		Assert.AreEqual(code, error.Code);
	}

	[TestMethod]
	public async Task LoginWithUsernameReturnsProfileAndUserDataRole()
	{
		const string registered = """
			{"AccountInfo":{"Username":"test","PrivateInfo":{"Email":"test@example.com"}},
			"PlayerProfile":{"DisplayName":"Test"},"UserData":{"role":{"Value":"admin"},"theme":{"Value":"light"}}}
			""";
		transport.Profile = registered;
		AuthResponse login = await Service().LoginAsync(new("test", "password"), default);
		Assert.IsTrue(transport.Requests.Single() is LoginWithPlayFabRequest { Username: "test" }, "Username login");
		Assert.IsTrue(login.SessionTicket == "ticket" && login.Player is
			{ Name: "Test", Type: PlayerType.User, Role: PlayerRole.Admin, Theme: Theme.Light }, "Profile or role");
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
		await ExpectError(() => Service().ProviderLoginAsync(new("", ProviderId.Google, false), default), ErrorCode.InvalidProviderCredential);
		Assert.AreEqual(0, transport.Requests.Count);
	}

	[TestMethod]
	public async Task TicketLoadsRoleWithProfile()
	{
		transport.Reply = request => request switch
		{
			PlayFab.ServerModels.AuthenticateSessionTicketRequest =>
				"""{"UserInfo":{"PlayFabId":"ABC","Username":"alice","TitleInfo":{"TitlePlayerAccount":{"Id":"entity"}}}}""",
			PlayFab.ServerModels.GetUserDataRequest data when data.Keys.Contains("role") =>
				"""{"Data":{"role":{"Value":"moderator"},"theme":{"Value":"light"}}}""",
			_ => throw new InvalidOperationException("Unexpected PlayFab request")
		};

		Player? player = await Service().AuthenticateAsync("ticket", default);
		Assert.AreEqual(2, transport.Requests.Count);
		Assert.IsTrue(player is { Role: PlayerRole.Moderator, Theme: Theme.Light, EntityId: "entity" });
	}

	[TestMethod]
	public async Task RejectsLegacyGuestTicketBeforeLoadingProfile()
	{
		transport.Reply = _ => """{"UserInfo":{"PlayFabId":"ABC","CustomIdInfo":{"CustomId":"old"},"TitleInfo":{"TitlePlayerAccount":{"Id":"entity"}}}}""";
		Assert.IsNull(await Service().AuthenticateAsync("ticket", default));
		Assert.AreEqual(1, transport.Requests.Count);
	}

	[TestMethod]
	public async Task AcceptsGoogleTicketWithoutCredentials()
	{
		transport.Reply = request => request is PlayFab.ServerModels.AuthenticateSessionTicketRequest
			? """{"UserInfo":{"PlayFabId":"ABC","OpenIdInfo":[{"ConnectionId":"google"}],"TitleInfo":{"TitlePlayerAccount":{"Id":"entity"}}}}"""
			: "{}";
		Player? player = await Service().AuthenticateAsync("ticket", default);
		Assert.IsTrue(player is { Type: PlayerType.User, Providers: [ProviderId.Google] });
	}

	[TestMethod]
	public async Task GoogleLoginDoesNotCreateAccount()
	{
		transport.Profile = """{"AccountInfo":{"OpenIdInfo":[{"ConnectionId":"google"}]}}""";
		AuthResponse google = await Service().ProviderLoginAsync(new("token", ProviderId.Google, false), default);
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
		await ExpectError(() => Service().ProviderLoginAsync(new("token", ProviderId.Google, false), default),
			ErrorCode.LoginFailed);
	}
}
