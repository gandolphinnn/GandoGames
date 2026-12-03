namespace GandoGames.Api;

public sealed record AliveResponse(string Status);
public sealed record ApiError(string Error);
public sealed record LoginRequest(string Email, string Password);
public sealed record RegisterRequest(string Email, string Password, string Username);
public sealed record GuestLoginRequest(string CustomId);
public sealed record GamePlayer(string Id, string Name, string EntityId, string Type,
    string Icon, string Theme, string Language, string Role);
public sealed record AuthResponse(GamePlayer Player, string SessionTicket);

