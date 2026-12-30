using Microsoft.Extensions.Logging;
using PlayFab;
using PlayFab.ClientModels;
using ServerModels = PlayFab.ServerModels;

namespace Api.Common;

public sealed partial class PlayFabDbContext
{
	private static readonly List<string> UserDataKeys = ["theme", "icon", "language", "role"];
	private static readonly GetPlayerCombinedInfoRequestParams InfoRequestParameters = new()
	{
		GetPlayerProfile = true,
		GetUserAccountInfo = true,
		GetUserData = true,
		UserDataKeys = UserDataKeys,
	};

	public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(request.Term) || string.IsNullOrEmpty(request.Password))
			throw new ApiException(ErrorCode.InvalidCredentials);
		Task<PlayFabResult<LoginResult>> login = request.Term.Contains('@')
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
		PlayFabResult<LoginResult> result = await login.WaitAsync(ct);
		return ToAuthResponse(ErrorCatcher(result, ErrorCode.InvalidCredentials));
	}

	public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
	{
		PlayFabResult<RegisterPlayFabUserResult> response = await Client.RegisterPlayFabUserAsync(new()
		{
			Username = request.Username,
			DisplayName = request.Username,
			Email = request.Email,
			Password = request.Password,
			RequireBothUsernameAndEmail = true,
		}).WaitAsync(ct);
		RegisterPlayFabUserResult result = ErrorCatcher(response, ErrorCode.InvalidData);
		Player player = ToPlayer(result.PlayFabId, result.EntityToken.Entity.Id, request.Username,
			request.Username, request.Email, [], _ => null);
		return new(player, result.SessionTicket);
	}

	public async Task<AuthResponse> ProviderLoginAsync(ProviderLoginRequest request, CancellationToken ct)
	{
		if (request.Provider != ProviderId.Google || string.IsNullOrWhiteSpace(request.IdToken))
			throw new ApiException(ErrorCode.InvalidProviderCredential);

		PlayFabResult<LoginResult> pfResult = await Client.LoginWithOpenIdConnectAsync(new()
		{
			ConnectionId = "google",
			IdToken = request.IdToken,
			CreateAccount = request.Register,
			InfoRequestParameters = InfoRequestParameters,
		}).WaitAsync(ct);
		LoginResult result = ErrorCatcher(pfResult, request.Register ? ErrorCode.InvalidProviderCredential : ErrorCode.LoginFailed);

		if (!result.NewlyCreated)
			return ToAuthResponse(result);

		string id = result.PlayFabId;
		int hash = 0;
		foreach (char c in id) hash = (hash * 31 + c) % 1_000_000;
		string name = $"USER{hash:D6}";
		try
		{
			await SetDisplayNameAsync(id, name, ct);
		}
		catch (Exception ex) when (!ct.IsCancellationRequested)
		{
			log.LogWarning(ex, "Unable to persist initial display name");
		}

		return ToAuthResponse(result, name);
	}

	public async Task SetDisplayNameAsync(string id, string name, CancellationToken ct)
	{
		PlayFabResult<PlayFab.AdminModels.UpdateUserTitleDisplayNameResult> result = await Admin.UpdateUserTitleDisplayNameAsync(new()
		{
			PlayFabId = id,
			DisplayName = name,
		}).WaitAsync(ct);
		string displayName = ErrorCatcher(result, ErrorCode.InvalidName).DisplayName;
		if (displayName != null && displayName != name)
			throw new ApiException(ErrorCode.InvalidName);
	}

	public async Task<Player?> AuthenticateAsync(string ticket, CancellationToken ct)
	{
		PlayFabResult<ServerModels.AuthenticateSessionTicketResult> response =
			await Server.AuthenticateSessionTicketAsync(new() { SessionTicket = ticket }).WaitAsync(ct);
		ServerModels.AuthenticateSessionTicketResult result;
		try
		{
			result = ErrorCatcher(response, ErrorCode.SessionExpired);
		}
		catch (ApiException ex) when (ex.Code == ErrorCode.SessionExpired)
		{
			return null;
		}
		if (result.IsSessionTicketExpired == true || result.UserInfo?.PlayFabId is not { Length: > 0 } id
			|| result.UserInfo.TitleInfo?.TitlePlayerAccount?.Id is not { Length: > 0 } entityId)
			return null;

		ServerModels.UserAccountInfo user = result.UserInfo;
		if (string.IsNullOrWhiteSpace(user.Username) && string.IsNullOrWhiteSpace(user.PrivateInfo?.Email)
			&& user.OpenIdInfo?.Any(provider => provider.ConnectionId == "google") != true)
			return null;

		Dictionary<string, ServerModels.UserDataRecord> data = await ProfileAsync(id, ct);
		Session.ClientSessionTicket = ticket;
		return ToPlayer(id, entityId, user.TitleInfo.DisplayName,
			user.Username, user.PrivateInfo?.Email, user.OpenIdInfo?.Select(p => p.ConnectionId),
			key => data.GetValueOrDefault(key)?.Value);
	}

	public async Task<Dictionary<string, ServerModels.UserDataRecord>> ProfileAsync(string id, CancellationToken ct)
	{
		ServerModels.GetUserDataResult result = ErrorCatcher(await Server.GetUserDataAsync(new()
		{
			PlayFabId = id,
			Keys = UserDataKeys
		}).WaitAsync(ct));
		return result.Data ?? [];
	}

	private static AuthResponse ToAuthResponse(LoginResult result, string? name = null)
	{
		GetPlayerCombinedInfoResultPayload payload = result.InfoResultPayload;
		UserAccountInfo? info = payload?.AccountInfo;
		Player player = ToPlayer(result.PlayFabId, result.EntityToken.Entity.Id, name ?? payload?.PlayerProfile?.DisplayName,
			info?.Username, info?.PrivateInfo?.Email, info?.OpenIdInfo?.Select(p => p.ConnectionId),
			key => payload?.UserData?.GetValueOrDefault(key)?.Value);
		return new(player, result.SessionTicket);
	}

	private static Player ToPlayer(string id, string entityId, string? name, string? username,
		string? email, IEnumerable<string?>? connections, Func<string, string?> data)
	{
		T GetData<T>(string key, string fallback = "") where T : struct, Enum =>
			Enum.GetValues<T>().FirstOrDefault(value =>
				value.ToString().Equals(data(key) ?? fallback, StringComparison.OrdinalIgnoreCase));

		return new()
		{
			Id = id,
			EntityId = entityId,
			Name = name ?? username ?? "",
			Username = username,
			Email = email,
			Providers = connections?.Contains("google") == true ? [ProviderId.Google] : [],
			Type = PlayerType.User,
			Role = GetData<PlayerRole>("role", "none"),
			Theme = GetData<Theme>("theme"),
			Icon = GetData<IconType>("icon"),
			Language = GetData<LangCode>("language")
		};
	}
}
