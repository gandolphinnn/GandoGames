using System.Net;

namespace api;

/// <summary>Application errors grouped by the HTTP status returned by ApiException.</summary>
public enum ErrorCode
{
	// 400 - Bad Request
	BotsNotSupported,
	CannotKickSelf,
	InvalidData,
	InvalidEmail,
	InvalidIcon,
	InvalidLanguage,
	InvalidName,
	InvalidProviderCredential,
	MessageEmpty,
	MessageTooLong,
	PasswordTooShort,

	// 401 - Unauthorized
	InvalidCredentials,
	LoginFailed,
	SessionExpired,
	Unauthorized,

	// 403 - Forbidden
	Forbidden,
	NotInRoom,
	NotRoomHost,
	RoomClosed,

	// 404 - Not Found
	GameNotFound,
	PlayerNotFound,
	RoomNotFound,

	// 409 - Conflict
	AlreadyInRoom,
	EmailTaken,
	GameStarted,
	LoginMethodAlreadyLinked,
	MaxPlayersExceeded,
	NameTaken,
	NoActiveGame,
	NotEnoughPlayers,
	PlayerAlreadyInRoom,
	RoomFull,

	// 500 - Internal Server Error
	InternalServerError,

	// 501 - Not Implemented
	NotImplemented,
}

public sealed class ApiException(ErrorCode code) : Exception(code.ToString())
{
	public ErrorCode Code { get; } = code;

	public HttpStatusCode Status => GetStatusFromCode(Code);

	public static HttpStatusCode GetStatusFromCode(ErrorCode code) => code switch
	{
		ErrorCode.BotsNotSupported or
		ErrorCode.CannotKickSelf or
		ErrorCode.InvalidData or
		ErrorCode.InvalidEmail or
		ErrorCode.InvalidIcon or
		ErrorCode.InvalidLanguage or
		ErrorCode.InvalidName or
		ErrorCode.InvalidProviderCredential or
		ErrorCode.MessageEmpty or
		ErrorCode.MessageTooLong or
		ErrorCode.PasswordTooShort => HttpStatusCode.BadRequest,

		ErrorCode.InvalidCredentials or
		ErrorCode.LoginFailed or
		ErrorCode.SessionExpired or
		ErrorCode.Unauthorized => HttpStatusCode.Unauthorized,

		ErrorCode.Forbidden or
		ErrorCode.NotInRoom or
		ErrorCode.NotRoomHost or
		ErrorCode.RoomClosed => HttpStatusCode.Forbidden,

		ErrorCode.GameNotFound or
		ErrorCode.PlayerNotFound or
		ErrorCode.RoomNotFound => HttpStatusCode.NotFound,

		ErrorCode.AlreadyInRoom or
		ErrorCode.EmailTaken or
		ErrorCode.GameStarted or
		ErrorCode.LoginMethodAlreadyLinked or
		ErrorCode.MaxPlayersExceeded or
		ErrorCode.NameTaken or
		ErrorCode.NoActiveGame or
		ErrorCode.NotEnoughPlayers or
		ErrorCode.PlayerAlreadyInRoom or
		ErrorCode.RoomFull => HttpStatusCode.Conflict,

		ErrorCode.InternalServerError => HttpStatusCode.InternalServerError,

		ErrorCode.NotImplemented => HttpStatusCode.NotImplemented,
		_ => HttpStatusCode.InternalServerError
	};


	public ErrorResponse ToErrorResponse() => new(Code.ToString());
}
