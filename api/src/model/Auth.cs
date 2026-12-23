//const PASSWORD_MIN_LENGTH = 6;
//const PASSWORD_MAX_LENGTH = 100;
namespace api;

class LoginRequest {
	/** Username OR email */
	string term;
	string password;
}

class RegisterRequest {
	string username;
	string email;
	string password;
}

class ProviderLoginRequest {
	string idToken;
	string provider;
	bool? register;
}

class GuestLoginRequest {
	string customId;
}

/** Contains all public information about a game player */
class GamePlayer : PlayerData {
	/** Master player account ID */
	string id;
	/** Title player account ID */
	string entityId;
	EPlayerType type;
}

/** All information about the authenticated user visible just to them in the profile page */
class AuthResponse {
	Player player;
	string sessionTicket;
}