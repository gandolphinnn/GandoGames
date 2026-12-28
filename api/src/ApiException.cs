using System.Net;

namespace api;

public sealed class ApiException(ErrorCode code, string? message = null, Exception? innerException = null) : Exception(message, innerException)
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
}
