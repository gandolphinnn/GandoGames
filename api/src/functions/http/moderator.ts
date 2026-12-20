import { PlayerRole, API, GAMES_CONFIG, GameId, GameState, RoomData, ModeratorGameState, Player, ErrorCode } from '@gandogames/shared/dto';
import { PlayfabCtx } from '@gandogames/services';
import { InnerFunction, registerEndpoint } from '../..';

const moderatorRoles = ['moderator', 'admin'] as readonly PlayerRole[];
function ensureCallerPermissions(player: Player) {
	const isModerator = moderatorRoles.includes(player.role);
	if (!isModerator) throw new Error(ErrorCode.Unauthorized);
}

async function roomList() {
	const rooms = await PlayfabCtx.rooms.list();
	return Object.values(rooms)
		.map(r => {
			r.kickedPlayers = [];
			r.chat = [];
			return r as RoomData;
		});
}

async function roomGamesList() {
	const gamesIds = Object.keys(GAMES_CONFIG) as GameId[];
	const roomGamesIds = gamesIds.filter(g => GAMES_CONFIG[g].category == 'room');
	const games: ModeratorGameState[] = [];
	for(const gameId of roomGamesIds) {
		const list = await PlayfabCtx.roomGame(gameId).list();
		if (list)
			games.push(...Object.entries(list).map(([key, g]) => ({ roomId: key, gameId, ...g as GameState })));
	}
	return games;
}

const moderatorRoomListInner: InnerFunction<typeof API.moderator.rooms.list> = async (_body, _params, _notifier, player) => {
	ensureCallerPermissions(player);
	return {rooms: await roomList(), games: await roomGamesList()};
};

const moderatorRoomDeleteInner: InnerFunction<typeof API.moderator.rooms.delete> = async (_body, params, notifier, player) => {
	ensureCallerPermissions(player);

	await PlayfabCtx.rooms.delete(params.roomId);
	notifier.roomDeleted(params.roomId);
	return {rooms: await roomList(), games: await roomGamesList()};
};

const moderatorRoomGameDeleteInner: InnerFunction<typeof API.moderator.rooms.game_delete> = async (body, params, notifier, player) => {
	ensureCallerPermissions(player);

	await PlayfabCtx.roomGame(body.gameId).delete(params.roomId);
	return {rooms: await roomList(), games: await roomGamesList()};
};

registerEndpoint(API.moderator.rooms.list, moderatorRoomListInner);
registerEndpoint(API.moderator.rooms.delete, moderatorRoomDeleteInner);
registerEndpoint(API.moderator.rooms.game_delete, moderatorRoomGameDeleteInner);