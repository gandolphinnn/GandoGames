export enum ErrorCode {
	AlreadyInRoom = 'AlreadyInRoom',
	BotsNotSupported = 'BotsNotSupported',
	CannotKickSelf = 'CannotKickSelf',
	EmailTaken = 'EmailTaken',
	GameNotFound = 'GameNotFound',
	GameStarted = 'GameStarted',
	InternalServerError = 'InternalServerError',
	InvalidCredentials = 'InvalidCredentials',
	InvalidEmail = 'InvalidEmail',
	InvalidIcon = 'InvalidIcon',
	InvalidLanguage = 'IncodevalidLanguage',
	InvalidName = 'InvalidName',
	InvalidData = 'InvalidParameters',
	InvalidProviderCredential = 'InvalidProviderCredential',
	LoginFailed = 'LoginFailed',
	LoginMethodAlreadyLinked = 'LoginMethodAlreadyLinked',
	MaxPlayersExceeded = 'MaxPlayersExceeded',
	MessageEmpty = 'MessageEmpty',
	MessageTooLong = 'MessageTooLong',
	NameTaken = 'NameTaken',
	NoActiveGame = 'NoActiveGame',
	NotEnoughPlayers = 'NotEnoughPlayers',
	NotImplemented = 'NotImplemented',
	NotInRoom = 'NotInRoom',
	NotRoomHost = 'NotRoomHost',
	PasswordTooShort = 'PasswordTooShort',
	PlayerAlreadyInRoom = 'PlayerAlreadyInRoom',
	PlayerNotFound = 'PlayerNotFound',
	PlayerNotFoundInRoom = 'PlayerNotFoundInRoom',
	RoomClosed = 'RoomClosed',
	RoomFull = 'RoomFull',
	RoomNotFound = 'RoomNotFound',
	SessionExpired = 'SessionExpired',
	Unauthorized = 'Unauthorized',
}

export class GandoError extends Error {
	public readonly code: ErrorCode;
	public readonly httpStatus: number = 500;

	constructor(code: ErrorCode, httpStatus = 500, cause?: unknown) {
		super(code, { cause });
		this.code = code;
		this.httpStatus = httpStatus;
	}
}