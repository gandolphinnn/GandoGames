import type { ChatSendRequest, FriendsListResponse, GameActionRequest,
	GameId, GameRequest, GameState,
	ModeratorRoomsListResponse, NegotiateQuery, NegotiateResponse, ProfileData, ProfileUpdateRequest,
	RoomAccessSetRequest, RoomCreateRequest, RoomData, RoomInviteRequest } from '.';

import { generatedAPI } from './generated/endpoints';
import { endpoint } from './endpoint-types';
export * from './endpoint-types';
export type AliveResponse = import('./generated/schema').components['schemas']['aliveResponse'];

export const API = {
	...generatedAPI,
	chat: {
		send: endpoint<ChatSendRequest, void>()('chat_send', 'POST', 'rooms/{roomId}/chat'),
	},
	friends: {
		list: endpoint<void, FriendsListResponse>()('friends_list', 'GET', 'friends'),
		/** Send a friend request (accepts automatically when the target already requested the caller). */
		request: endpoint<void, void>()('friends_request', 'POST', 'friends/{friendId}/request'),
		accept: endpoint<void, void>()('friends_accept', 'POST', 'friends/{friendId}/accept'),
		/** Decline an incoming request, cancel an outgoing one, or unfriend. */
		remove: endpoint<void, void>()('friends_remove', 'DELETE', 'friends/{friendId}'),
	},
	game: {
		/**
		 * The caller's public view of the game state. A safe read whose input (`game`) is a JSON
		 * body, which is exactly what QUERY exists for — GET could only smuggle it into the URL.
		 */
		state: endpoint<GameRequest, GameState | null>()('game_state', 'QUERY', 'game/state'),
		/** Play a move; returns the caller's updated public state. */
		action: endpoint<GameActionRequest, GameState | null>()('game_action', 'POST', 'game/action'),
		/** Host only: end the current game and return the room to the lobby. */
		reset: endpoint<GameRequest, GameState>()('game_reset', 'POST', 'game/reset'),
	},
	moderator: {
		rooms: {
			list: endpoint<void, ModeratorRoomsListResponse>()('moderator_rooms_list', 'GET', 'moderator/rooms'),
			delete: endpoint<void, ModeratorRoomsListResponse>()('moderator_rooms_delete', 'DELETE', 'moderator/rooms/{roomId}'),
			game_delete: endpoint<{ gameId: GameId }, ModeratorRoomsListResponse>()('moderator_rooms_game_delete', 'POST', 'moderator/rooms/game/{roomId}'),
		},
	},
	profile: {
		get: endpoint<void, ProfileData>()('profile_get', 'GET', 'profile'),
		/** Partially update the caller's profile; returns the resulting full profile. */
		update: endpoint<ProfileUpdateRequest, ProfileData>()('profile_update', 'PATCH', 'profile'),
		/** Permanently delete the caller's account. */
		delete: endpoint<void, void>()('profile_delete', 'DELETE', 'profile'),
	},
	rooms: {
		create: endpoint<RoomCreateRequest, RoomData>()('room_create', 'POST', 'rooms'),
		list: endpoint<void, RoomData[]>()('room_list', 'GET', 'rooms'),
		get: endpoint<void, RoomData>()('room_get', 'GET', 'rooms/{roomId}'),
		join: endpoint<void, RoomData>()('room_join', 'POST', 'rooms/{roomId}/join'),
		leave: endpoint<void, void>()('room_leave', 'POST', 'rooms/{roomId}/leave'),
		/** Host only: start the game. */
		start: endpoint<void, RoomData>()('room_start', 'POST', 'rooms/{roomId}/start'),
		/** Host only: replace the room's access policy. */
		setAccess: endpoint<RoomAccessSetRequest, RoomData>()('room_access', 'PUT', 'rooms/{roomId}/access'),
		/** Host only: invite a friend (delivered as a SignalR `roomInvite`). */
		invite: endpoint<RoomInviteRequest, void>()('room_invite', 'POST', 'rooms/{roomId}/invite'),
		/** Host only: remove another player from the room. */
		kick: endpoint<void, RoomData>()('room_kick', 'DELETE', 'rooms/{roomId}/players/{playerId}'),
		/** Host only: add a bot to the room. */
		addBot: endpoint<void, void>()('room_add_bot', 'POST', 'rooms/{roomId}/add_bot'),
		/** Host only: delete the room. */
		delete: endpoint<void, void>()('room_delete', 'DELETE', 'rooms/{roomId}'),
	},
	signalr: {
		/**
		 * POST is fixed by the SignalR protocol. `userId` must travel in the query string:
		 * the signalRConnectionInfo input binding reads it before the handler runs.
		 */
		negotiate: endpoint<void, NegotiateResponse, NegotiateQuery>()('signalr_negotiate', 'POST', 'signalr/negotiate'),
	},
};
