using Microsoft.Extensions.Configuration;
using PlayFab;
using PlayFab.Internal;
using Microsoft.Extensions.Logging;

namespace Api.Common;

public sealed partial class PlayFabDbContext(IConfiguration config, ILogger<PlayFabDbContext> log)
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
