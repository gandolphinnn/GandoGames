namespace api;

public sealed record LoginRequest(string Term, string Password);
public sealed record RegisterRequest(string Username, string Email, string Password);
public sealed record ProviderLoginRequest(string IdToken, [property: System.Text.Json.Serialization.JsonRequired] ProviderId Provider, bool? Register = null);
public sealed record GuestLoginRequest(string CustomId);
public sealed record AuthResponse(Player Player, string SessionTicket);
public sealed record AliveResponse(string Status);
public sealed record ErrorResponse(string Error);

public static class Limits
{
	public const int PASSWORD_MIN_LENGTH = 6, PASSWORD_MAX_LENGTH = 100;
	public const int USERNAME_MIN_LENGTH = 4, USERNAME_MAX_LENGTH = 20;
	public static readonly System.Text.RegularExpressions.Regex USERNAME_REGEX =
		new($"^[a-zA-Z0-9_-]{{{USERNAME_MIN_LENGTH},{USERNAME_MAX_LENGTH}}}$");
	public const int DISPLAY_NAME_MIN_LENGTH = 3, DISPLAY_NAME_MAX_LENGTH = 25;
	public const int CHAT_MESSAGE_MAX_LENGTH = 500, ROOM_ID_LENGTH = 6;
}
