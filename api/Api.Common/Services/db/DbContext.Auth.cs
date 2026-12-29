using System.Text.Json;
using PlayFab;
using PlayFab.ClientModels;

namespace Api.Common;

public sealed partial class DbContext
{
	// One instance per invocation. PlayFab stores session state on the client.
	private readonly PlayFabAuthenticationContext session = new();
	private PlayFabClientInstanceAPI? client;
	private PlayFabClientInstanceAPI Client => client ??= new(new PlayFabApiSettings
	{
		TitleId = Required("PLAYFAB_TITLE_ID")
	}, session);

	private static GetPlayerCombinedInfoRequestParams ProfileInfo() => new()
	{
		GetPlayerProfile = true,
		GetUserAccountInfo = true,
		GetUserData = true,
		UserDataKeys = ["theme", "icon", "language"],
		GetUserReadOnlyData = true,
		UserReadOnlyDataKeys = ["role"]
	};

	public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken ct)
	{
		PlayFabResult<LoginResult> result = request.Term.Contains('@')
			? await Client.LoginWithEmailAddressAsync(new()
			{
				Email = request.Term, Password = request.Password, InfoRequestParameters = ProfileInfo()
			}).WaitAsync(ct)
			: await Client.LoginWithPlayFabAsync(new()
			{
				Username = request.Term, Password = request.Password, InfoRequestParameters = ProfileInfo()
			}).WaitAsync(ct);
		return LoginResultOrThrow(result, ErrorCode.InvalidCredentials);
	}

	public async Task<RegisterPlayFabUserResult> RegisterAsync(RegisterRequest request, CancellationToken ct)
	{
		PlayFabResult<RegisterPlayFabUserResult> result = await Client.RegisterPlayFabUserAsync(new()
		{
			Username = request.Username,
			DisplayName = request.Username,
			Email = request.Email,
			Password = request.Password,
			RequireBothUsernameAndEmail = true
		}).WaitAsync(ct);
		if (result.Error == null) return result.Result;
		throw result.Error.Error switch
		{
			PlayFabErrorCode.InvalidEmailAddress => new ApiException(ErrorCode.InvalidEmail),
			PlayFabErrorCode.EmailAddressNotAvailable => new ApiException(ErrorCode.EmailTaken),
			PlayFabErrorCode.InvalidUsername => new ApiException(ErrorCode.InvalidName),
			PlayFabErrorCode.UsernameNotAvailable => new ApiException(ErrorCode.NameTaken),
			PlayFabErrorCode.InvalidParams or PlayFabErrorCode.InvalidPassword =>
				new ApiException(ErrorCode.InvalidData),
			_ => new InvalidOperationException($"PlayFab registration failed: {result.Error.Error}")
		};
	}

	public async Task<LoginResult> GuestLoginAsync(string customId, CancellationToken ct)
	{
		PlayFabResult<LoginResult> result = await Client.LoginWithCustomIDAsync(new()
		{
			CustomId = customId, CreateAccount = true, InfoRequestParameters = ProfileInfo()
		}).WaitAsync(ct);
		return LoginResultOrThrow(result, ErrorCode.LoginFailed);
	}

	public async Task<LoginResult> ProviderLoginAsync(string token, bool register, CancellationToken ct)
	{
		PlayFabResult<LoginResult> result = await Client.LoginWithOpenIdConnectAsync(new()
		{
			ConnectionId = "google", IdToken = token, CreateAccount = register, InfoRequestParameters = ProfileInfo()
		}).WaitAsync(ct);
		return register
			? LoginResultOrThrow(result, ErrorCode.InvalidProviderCredential)
			: LoginResultOrThrow(result, ErrorCode.LoginFailed);
	}

	private static LoginResult LoginResultOrThrow(PlayFabResult<LoginResult> result, ErrorCode code)
	{
		if (result.Error == null) return result.Result;
		if (result.Error.HttpCode is >= 500 or 429 || result.Error.Error == PlayFabErrorCode.InvalidTitleId)
			throw new InvalidOperationException($"PlayFab login failed: {result.Error.Error}");
		throw new ApiException(code);
	}

	public async Task SetDisplayNameAsync(string id, string name, CancellationToken ct)
	{
		PlayFabResult<PlayFab.AdminModels.UpdateUserTitleDisplayNameResult> result = await Admin.UpdateUserTitleDisplayNameAsync(new()
		{
			PlayFabId = id, DisplayName = name
		}).WaitAsync(ct);
		if (result.Error?.Error is PlayFabErrorCode.ProfaneDisplayName or PlayFabErrorCode.InvalidParams)
			throw new ApiException(ErrorCode.InvalidName);
		if (result.Error?.Error == PlayFabErrorCode.NameNotAvailable) throw new ApiException(ErrorCode.NameTaken);
		Check(result.Error);
		if (result.Result.DisplayName != null && result.Result.DisplayName != name)
			throw new ApiException(ErrorCode.InvalidName);
	}

	private static readonly SemaphoreSlim GuestRegistryLock = new(1, 1);

	public async Task TrackGuestAsync(string id, CancellationToken ct)
	{
		const string key = "guest_player_ids";
		await GuestRegistryLock.WaitAsync(ct);
		try
		{
			PlayFabResult<PlayFab.ServerModels.GetTitleDataResult> registry =
				await Server.GetTitleInternalDataAsync(new() { Keys = [key] }).WaitAsync(ct);
			Check(registry.Error);
			string json = registry.Result.Data?.GetValueOrDefault(key) ?? "[]";
			List<string> ids = JsonSerializer.Deserialize<List<string>>(json) ?? [];
			if (ids.Contains(id)) return;
			ids.Add(id);
			Check((await Server.SetTitleInternalDataAsync(new()
			{
				Key = key, Value = JsonSerializer.Serialize(ids)
			}).WaitAsync(ct)).Error);
		}
		finally
		{
			GuestRegistryLock.Release();
		}
	}
}
