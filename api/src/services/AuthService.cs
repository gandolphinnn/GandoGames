using System.Net;
using System.Net.Http.Headers;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using PlayFab.ClientModels;

namespace api;

public sealed class PlayerContext
{
	public Player? Current { get; internal set; }
}

public sealed class AuthService(DbContext db, PlayerContext context, ILogger<AuthService> log)
{
	public async Task<Player?> AuthenticateAsync(HttpRequestData request, CancellationToken ct)
	{
		if (!request.Headers.TryGetValues("Authorization", out IEnumerable<string>? headers)
			|| headers.ToArray() is not [string header]
			|| !AuthenticationHeaderValue.TryParse(header, out AuthenticationHeaderValue? auth)
			|| !auth.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase)
			|| string.IsNullOrWhiteSpace(auth.Parameter)) return null;

		PlayFab.ServerModels.UserAccountInfo? user = await db.AuthenticateAsync(auth.Parameter, ct);
		if (user?.PlayFabId is not { Length: > 0 } id) return null;
		Dictionary<string, PlayFab.ServerModels.UserDataRecord> data = await db.ProfileAsync(id, ct);
		return context.Current = Profile(id, user.TitleInfo.TitlePlayerAccount.Id, user.TitleInfo.DisplayName,
			user.Username, user.PrivateInfo?.Email, user.OpenIdInfo?.Select(p => p.ConnectionId),
			key => data.GetValueOrDefault(key)?.Value, await db.RoleAsync(id, ct));
	}

	public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(request.Term) || string.IsNullOrEmpty(request.Password))
			throw new ApiException(HttpStatusCode.Unauthorized, "InvalidCredentials");
		return Response(await db.LoginAsync(request, ct));
	}

	public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
	{
		if (request.Username is not { Length: >= Limits.USERNAME_MIN_LENGTH and <= Limits.USERNAME_MAX_LENGTH }
			|| request.Username.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('_' or '-')))
			throw new ApiException(HttpStatusCode.BadRequest, "InvalidName");
		if (string.IsNullOrWhiteSpace(request.Email))
			throw new ApiException(HttpStatusCode.BadRequest, "InvalidEmail");
		if (request.Password is not { Length: >= Limits.PASSWORD_MIN_LENGTH })
			throw new ApiException(HttpStatusCode.BadRequest, "PasswordTooShort");
		if (request.Password.Length > Limits.PASSWORD_MAX_LENGTH)
			throw new ApiException(HttpStatusCode.BadRequest, "InvalidParameters");

		RegisterPlayFabUserResult result = await db.RegisterAsync(request, ct);
		Player player = Profile(result.PlayFabId, result.EntityToken.Entity.Id, request.Username,
			request.Username, request.Email, [], _ => null, PlayerRole.None);
		return new(player, result.SessionTicket);
	}

	public async Task<AuthResponse> GuestLoginAsync(GuestLoginRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(request.CustomId))
			throw new ApiException(HttpStatusCode.BadRequest, "InvalidParameters");
		LoginResult result = await db.GuestLoginAsync(request.CustomId, ct);
		if (!result.NewlyCreated) return Response(result);

		string name = await AssignNameAsync(result.PlayFabId, PlayerType.Guest, ct);
		try
		{
			await db.TrackGuestAsync(result.PlayFabId, ct);
		}
		catch (Exception ex) when (!ct.IsCancellationRequested)
		{
			log.LogWarning(ex, "Unable to update guest registry");
		}
		return Response(result, name);
	}

	public async Task<AuthResponse> ProviderLoginAsync(ProviderLoginRequest request, CancellationToken ct)
	{
		if (request.Provider != ProviderId.Google || string.IsNullOrWhiteSpace(request.IdToken))
			throw new ApiException(HttpStatusCode.BadRequest, "InvalidProviderCredential");
		LoginResult result = await db.ProviderLoginAsync(request.IdToken, request.Register == true, ct);
		string? name = result.NewlyCreated ? await AssignNameAsync(result.PlayFabId, PlayerType.User, ct) : null;
		return Response(result, name);
	}

	private async Task<string> AssignNameAsync(string id, PlayerType type, CancellationToken ct)
	{
		int hash = 0;
		foreach (char c in id) hash = (hash * 31 + c) % 1_000_000;
		string name = $"{type.ToString().ToUpperInvariant()}{hash:D6}";
		try
		{
			await db.SetDisplayNameAsync(id, name, ct);
		}
		catch (Exception ex) when (!ct.IsCancellationRequested)
		{
			log.LogWarning(ex, "Unable to persist initial display name");
		}
		return name;
	}

	private static AuthResponse Response(LoginResult result, string? name = null)
	{
		GetPlayerCombinedInfoResultPayload payload = result.InfoResultPayload;
		UserAccountInfo? info = payload?.AccountInfo;
		Player player = Profile(result.PlayFabId, result.EntityToken.Entity.Id, name ?? payload?.PlayerProfile?.DisplayName,
			info?.Username, info?.PrivateInfo?.Email, info?.OpenIdInfo?.Select(p => p.ConnectionId),
			key => payload?.UserData?.GetValueOrDefault(key)?.Value,
			DbContext.ParseRole(payload?.UserReadOnlyData?.GetValueOrDefault("role")?.Value));
		return new(player, result.SessionTicket);
	}

	private static Player Profile(string id, string entityId, string? name, string? username,
		string? email, IEnumerable<string?>? connections, Func<string, string?> data, PlayerRole role)
	{
		bool registered = !string.IsNullOrEmpty(email) || !string.IsNullOrEmpty(username)
			|| connections?.Any(connection => connection != null) == true;

		T Preference<T>(string key) where T : struct, Enum =>
			Enum.GetValues<T>().FirstOrDefault(value =>
				value.ToString().Equals(data(key), StringComparison.OrdinalIgnoreCase));

		return new()
		{
			Id = id,
			EntityId = entityId,
			Name = name ?? username ?? "",
			Username = username,
			Email = email,
			Providers = connections?.Contains("google") == true ? [ProviderId.Google] : [],
			Type = registered ? PlayerType.User : PlayerType.Guest,
			Role = role,
			Theme = Preference<Theme>("theme"),
			Icon = Preference<IconType>("icon"),
			Language = Preference<LangCode>("language")
		};
	}
}
