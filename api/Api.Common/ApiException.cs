namespace Api.Common;

public sealed class ApiException(ErrorCode code, string? message = null, Exception? innerException = null) : Exception(message, innerException)
{
	public ErrorCode Code { get; } = code;
}
