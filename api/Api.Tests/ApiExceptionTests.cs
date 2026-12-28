using System.Net;
using api;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GandoGames.Api.Tests;

[TestClass]
public sealed class ApiExceptionTests
{
	[DataTestMethod]
	[DataRow(ErrorCode.BotsNotSupported, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.CannotKickSelf, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.InvalidData, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.InvalidEmail, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.InvalidIcon, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.InvalidLanguage, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.InvalidName, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.InvalidProviderCredential, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.MessageEmpty, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.MessageTooLong, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.PasswordTooShort, HttpStatusCode.BadRequest)]
	[DataRow(ErrorCode.InvalidCredentials, HttpStatusCode.Unauthorized)]
	[DataRow(ErrorCode.LoginFailed, HttpStatusCode.Unauthorized)]
	[DataRow(ErrorCode.SessionExpired, HttpStatusCode.Unauthorized)]
	[DataRow(ErrorCode.Unauthorized, HttpStatusCode.Unauthorized)]
	[DataRow(ErrorCode.Forbidden, HttpStatusCode.Forbidden)]
	[DataRow(ErrorCode.NotInRoom, HttpStatusCode.Forbidden)]
	[DataRow(ErrorCode.NotRoomHost, HttpStatusCode.Forbidden)]
	[DataRow(ErrorCode.RoomClosed, HttpStatusCode.Forbidden)]
	[DataRow(ErrorCode.GameNotFound, HttpStatusCode.NotFound)]
	[DataRow(ErrorCode.PlayerNotFound, HttpStatusCode.NotFound)]
	[DataRow(ErrorCode.RoomNotFound, HttpStatusCode.NotFound)]
	[DataRow(ErrorCode.AlreadyInRoom, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.EmailTaken, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.GameStarted, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.LoginMethodAlreadyLinked, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.MaxPlayersExceeded, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.NameTaken, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.NoActiveGame, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.NotEnoughPlayers, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.PlayerAlreadyInRoom, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.RoomFull, HttpStatusCode.Conflict)]
	[DataRow(ErrorCode.InternalServerError, HttpStatusCode.InternalServerError)]
	[DataRow(ErrorCode.NotImplemented, HttpStatusCode.NotImplemented)]
	public void ReturnsExpectedHttpStatusAndErrorCode(ErrorCode code, HttpStatusCode status)
	{
		ApiException exception = new(code);
		Assert.AreEqual(status, exception.Status);
		Assert.AreEqual(code.ToString(), exception.ToErrorResponse().Error);
	}
}
