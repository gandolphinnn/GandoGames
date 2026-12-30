using Microsoft.Extensions.Configuration;
using PlayFab;
using PlayFab.Internal;
using PlayFab.ServerModels;

namespace Api.Common;

public sealed partial class PlayFabDbContext(IConfiguration config)
{
	private string Required(string key) => !string.IsNullOrWhiteSpace(config[key])
		? config[key]! : throw new InvalidOperationException($"Missing {key}");

	// One instance per invocation. PlayFab stores session state on the client.
	private readonly PlayFabAuthenticationContext Session = new();
	private PlayFabApiSettings ApiSettings => field ??= new()
	{
		TitleId = Required("PLAYFAB_TITLE_ID"),
		DeveloperSecretKey = Required("PLAYFAB_SECRET_KEY")
	};

	private PlayFabClientInstanceAPI Client => field ??= new(ApiSettings, Session);
	private PlayFabServerInstanceAPI Server => field ??= new(ApiSettings);
	private PlayFabAdminInstanceAPI Admin => field ??= new(ApiSettings);

	public async Task<UserAccountInfo?> AuthenticateAsync(string ticket, CancellationToken ct)
	{
		PlayFabResult<AuthenticateSessionTicketResult> response =
			await Server.AuthenticateSessionTicketAsync(new() { SessionTicket = ticket }).WaitAsync(ct);
		AuthenticateSessionTicketResult result;
		try
		{
			result = ErrorCatcher(response, ErrorCode.SessionExpired);
		}
		catch (ApiException ex) when (ex.Code == ErrorCode.SessionExpired)
		{
			return null;
		}
		if (result.IsSessionTicketExpired == true || result.UserInfo == null) return null;
		Session.ClientSessionTicket = ticket;
		return result.UserInfo;
	}

	public async Task<Dictionary<string, UserDataRecord>> ProfileAsync(string id, CancellationToken ct)
	{
		GetUserDataResult result = ErrorCatcher(await Server.GetUserDataAsync(new()
		{
			PlayFabId = id,
			Keys = ["icon", "theme", "language"]
		}).WaitAsync(ct));
		return result.Data ?? [];
	}

	public async Task<PlayerRole> RoleAsync(string id, CancellationToken ct)
	{
		// Never grant permissions from client-writable UserData.
		GetUserDataResult result = ErrorCatcher(
			await Server.GetUserReadOnlyDataAsync(new() { PlayFabId = id, Keys = ["role"] }).WaitAsync(ct));
		return ParseRole(result.Data?.GetValueOrDefault("role")?.Value);
	}

	internal static PlayerRole ParseRole(string? value) => value switch
	{
		"admin" => PlayerRole.Admin,
		"moderator" => PlayerRole.Moderator,
		_ => PlayerRole.None
	};

	private static T ErrorCatcher<T>(PlayFabResult<T> result, ErrorCode? fallback = null) where T : PlayFabResultCommon
	{
		if (result.Error == null) return result.Result;

		PlayFabError error = result.Error;
		ErrorCode? code = error.Error switch
		{
			PlayFabErrorCode.InvalidUsername or PlayFabErrorCode.ProfaneDisplayName => ErrorCode.InvalidName,
			PlayFabErrorCode.UsernameNotAvailable or PlayFabErrorCode.NameNotAvailable => ErrorCode.NameTaken,
			PlayFabErrorCode.InvalidEmailAddress => ErrorCode.InvalidEmail,
			PlayFabErrorCode.EmailAddressNotAvailable => ErrorCode.EmailTaken,
			PlayFabErrorCode.AccountAlreadyLinked or PlayFabErrorCode.LinkedAccountAlreadyClaimed
				or PlayFabErrorCode.LinkedIdentifierAlreadyClaimed => ErrorCode.LoginMethodAlreadyLinked,
			PlayFabErrorCode.InvalidSessionTicket or PlayFabErrorCode.InvalidTicket => ErrorCode.SessionExpired,
			PlayFabErrorCode.InvalidTitleId => null,
			_ when error.HttpCode is 429 or >= 500 => null,
			_ => fallback
		};

		string message = $"PlayFab {typeof(T).Name}: {error.Error} (HTTP {error.HttpCode})";
		if (code == null) throw new InvalidOperationException(message);
		throw new ApiException(code.Value, message);
	}
}
