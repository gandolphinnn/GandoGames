namespace Api.Common;

/// <summary>Application errors grouped by the HTTP status returned by ApiException.</summary>
[TypeScriptEnum]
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

public sealed record ErrorResponse(ErrorCode Error);
