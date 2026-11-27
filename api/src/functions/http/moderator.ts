import { PlayerRole, API, GAMES_CONFIG, GameId, GameState, RoomData, GamePlayer } from '@gandogames/shared/dto';
import { InnerFunction, PlayfabCtx, registerEndpoint } from '../..';

const moderatorRoles = ['moderator', 'admin'] as readonly PlayerRole[];
function ensureCallerPermissions(player: GamePlayer) {
	const isModerator = moderatorRoles.includes(player.role);
	if (!isModerator) throw new Error('Unauthorized');
}


async function roomList() {
	const rooms = await PlayfabCtx.rooms.list();
	return rooms
		.map(r => {
			r.kickedPlayers = [];
			r.chat = [];
			return r as RoomData;
		});
}
async function roomGamesList() {
	const gamesIds = Object.keys(GAMES_CONFIG) as GameId[];
	const roomGamesIds = gamesIds.filter(g => GAMES_CONFIG[g].category == 'room');
	const games: GameState[] = [];
	for(const gameId of roomGamesIds) {
		const arr = await PlayfabCtx.roomGame(gameId).list();
		if (arr) games.push(...arr)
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

registerEndpoint(API.moderator.rooms.list, moderatorRoomListInner);
registerEndpoint(API.moderator.rooms.delete, moderatorRoomDeleteInner);