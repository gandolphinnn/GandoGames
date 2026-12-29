using Api.Common;
using System.Net;

namespace Api.Http;

internal static class HttpErrors
{
	public static HttpStatusCode Status(this ErrorCode code) => code switch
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
