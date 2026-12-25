namespace api;

public sealed record Empty;
public record Endpoint<TRequest, TResponse, TQuery>(
	string Key, string Name, string Method, string Path, bool NullableResponse = false);
public record Endpoint<TRequest, TResponse>(
	string Key, string Name, string Method, string Path, bool NullableResponse = false)
	: Endpoint<TRequest, TResponse, Empty>(Key, Name, Method, Path, NullableResponse);

/// <summary>HTTP contracts. Only entries with a Function trigger are deployed.</summary>
public static class Endpoints
{
	public static readonly Endpoint<Empty, AliveResponse> Alive =
		new("alive", "alive", "GET", "alive");

	public static readonly Endpoint<LoginRequest, AuthResponse> AuthLogin =
		new("auth.login", "auth_login", "POST", "auth/login");

	public static readonly Endpoint<ProviderLoginRequest, AuthResponse> AuthProviderLogin =
		new("auth.providerLogin", "auth_providerLogin", "POST", "auth/provider");

	public static readonly Endpoint<RegisterRequest, AuthResponse> AuthRegister =
		new("auth.register", "auth_register", "POST", "auth/register");

	public static readonly Endpoint<GuestLoginRequest, AuthResponse> AuthGuestLogin =
		new("auth.guestLogin", "auth_guestLogin", "POST", "auth/guestLogin");

	public static readonly Endpoint<Empty, Player> AuthCheck =
		new("auth.check", "auth_check", "GET", "auth/check");

	public static readonly Endpoint<ChatSendRequest, Empty> ChatSend =
		new("chat.send", "chat_send", "POST", "rooms/{roomId}/chat");

	public static readonly Endpoint<Empty, FriendsListResponse> FriendsList =
		new("friends.list", "friends_list", "GET", "friends");

	public static readonly Endpoint<Empty, Empty> FriendsRequest =
		new("friends.request", "friends_request", "POST", "friends/{friendId}/request");

	public static readonly Endpoint<Empty, Empty> FriendsAccept =
		new("friends.accept", "friends_accept", "POST", "friends/{friendId}/accept");

	public static readonly Endpoint<Empty, Empty> FriendsRemove =
		new("friends.remove", "friends_remove", "DELETE", "friends/{friendId}");

	public static readonly Endpoint<GameRequest, GameState<GamePlayer>> GameState =
		new("game.state", "game_state", "QUERY", "game/state", NullableResponse: true);

	public static readonly Endpoint<GameActionRequest, GameState<GamePlayer>> GameAction =
		new("game.action", "game_action", "POST", "game/action", NullableResponse: true);

	public static readonly Endpoint<GameRequest, GameState<GamePlayer>> GameReset =
		new("game.reset", "game_reset", "POST", "game/reset");

	public static readonly Endpoint<Empty, ModeratorRoomsListResponse> ModeratorRoomsList =
		new("moderator.rooms.list", "moderator_rooms_list", "GET", "moderator/rooms");

	public static readonly Endpoint<Empty, ModeratorRoomsListResponse> ModeratorRoomsDelete =
		new("moderator.rooms.delete", "moderator_rooms_delete", "DELETE", "moderator/rooms/{roomId}");

	public static readonly Endpoint<ModeratorGameDeleteRequest, ModeratorRoomsListResponse> ModeratorRoomsGame_delete =
		new("moderator.rooms.game_delete", "moderator_rooms_game_delete", "POST", "moderator/rooms/game/{roomId}");

	public static readonly Endpoint<ProfileUpdateRequest, PlayerData> ProfileUpdate =
		new("profile.update", "profile_update", "PATCH", "profile");

	public static readonly Endpoint<Empty, Empty> ProfileDelete =
		new("profile.delete", "profile_delete", "DELETE", "profile");

	public static readonly Endpoint<ProviderAddRequest, ProviderAddResponse> ProfileAddMethod =
		new("profile.addMethod", "profile_add_method", "POST", "profile/methods");

	public static readonly Endpoint<RoomCreateRequest, RoomData> RoomsCreate =
		new("rooms.create", "room_create", "POST", "rooms");

	public static readonly Endpoint<Empty, RoomData[]> RoomsList =
		new("rooms.list", "room_list", "GET", "rooms");

	public static readonly Endpoint<Empty, RoomData> RoomsGet =
		new("rooms.get", "room_get", "GET", "rooms/{roomId}");

	public static readonly Endpoint<Empty, RoomData> RoomsJoin =
		new("rooms.join", "room_join", "POST", "rooms/{roomId}/join");

	public static readonly Endpoint<Empty, Empty> RoomsLeave =
		new("rooms.leave", "room_leave", "POST", "rooms/{roomId}/leave");

	public static readonly Endpoint<Empty, RoomData> RoomsStart =
		new("rooms.start", "room_start", "POST", "rooms/{roomId}/start");

	public static readonly Endpoint<RoomAccessSetRequest, RoomData> RoomsSetAccess =
		new("rooms.setAccess", "room_access", "PUT", "rooms/{roomId}/access");

	public static readonly Endpoint<RoomInviteRequest, Empty> RoomsInvite =
		new("rooms.invite", "room_invite", "POST", "rooms/{roomId}/invite");

	public static readonly Endpoint<Empty, RoomData> RoomsKick =
		new("rooms.kick", "room_kick", "DELETE", "rooms/{roomId}/players/{playerId}");

	public static readonly Endpoint<Empty, Empty> RoomsAddBot =
		new("rooms.addBot", "room_add_bot", "POST", "rooms/{roomId}/add_bot");

	public static readonly Endpoint<Empty, Empty> RoomsDelete =
		new("rooms.delete", "room_delete", "DELETE", "rooms/{roomId}");

	public static readonly Endpoint<Empty, NegotiateResponse, NegotiateQuery> SignalrNegotiate =
		new("signalr.negotiate", "signalr_negotiate", "POST", "signalr/negotiate");
}