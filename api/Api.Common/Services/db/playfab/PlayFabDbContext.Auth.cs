using System.Text.Json;
using PlayFab;
using PlayFab.ClientModels;

namespace Api.Common;

public sealed partial class PlayFabDbContext
{
	private static readonly GetPlayerCombinedInfoRequestParams InfoRequestParameters = new()
	{
		GetPlayerProfile = true,
		GetUserAccountInfo = true,
		GetUserData = true,
		UserDataKeys = ["theme", "icon", "language"],
		GetUserReadOnlyData = true,
		UserReadOnlyDataKeys = ["role"],
	};

	public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken ct)
	{
		Task<PlayFabResult<LoginResult>> Login = request.Term.Contains('@')
			? Client.LoginWithEmailAddressAsync(new() {
				Email = request.Term,
				Password = request.Password,
				InfoRequestParameters = InfoRequestParameters,
			})
			: Client.LoginWithPlayFabAsync(new() {
				Username = request.Term,
				Password = request.Password,
				InfoRequestParameters = InfoRequestParameters,
			});
		PlayFabResult<LoginResult> result = await Login.WaitAsync(ct);
		return ErrorCatcher(result, ErrorCode.InvalidCredentials);
	}

	public async Task<RegisterPlayFabUserResult> RegisterAsync(RegisterRequest request, CancellationToken ct)
	{
		PlayFabResult<RegisterPlayFabUserResult> result = await Client.RegisterPlayFabUserAsync(new()
		{
			Username = request.Username,
			DisplayName = request.Username,
			Email = request.Email,
			Password = request.Password,
			RequireBothUsernameAndEmail = true,
		}).WaitAsync(ct);
		return ErrorCatcher(result, ErrorCode.InvalidData);
	}

	public async Task<LoginResult> GuestLoginAsync(string customId, CancellationToken ct)
	{
		PlayFabResult<LoginResult> result = await Client.LoginWithCustomIDAsync(new()
		{
			CustomId = customId,
			CreateAccount = true,
			InfoRequestParameters = InfoRequestParameters,
		}).WaitAsync(ct);
		return ErrorCatcher(result, ErrorCode.LoginFailed);
	}

	public async Task<LoginResult> ProviderLoginAsync(string token, bool register, CancellationToken ct)
	{
		PlayFabResult<LoginResult> result = await Client.LoginWithOpenIdConnectAsync(new()
		{
			ConnectionId = "google",
			IdToken = token,
			CreateAccount = register,
			InfoRequestParameters = InfoRequestParameters,
		}).WaitAsync(ct);
		return ErrorCatcher(result, register ? ErrorCode.InvalidProviderCredential : ErrorCode.LoginFailed);
	}

	public async Task SetDisplayNameAsync(string id, string name, CancellationToken ct)
	{
		PlayFabResult<PlayFab.AdminModels.UpdateUserTitleDisplayNameResult> result = await Admin.UpdateUserTitleDisplayNameAsync(new()
		{
			PlayFabId = id,
			DisplayName = name,
		}).WaitAsync(ct);
		string displayName = ErrorCatcher(result, ErrorCode.InvalidName).DisplayName;
		if (displayName != null && displayName!= name)
			throw new ApiException(ErrorCode.InvalidName);
	}
}
