import { API, GameId, GamePlayer, GameState, GAMES_CONFIG } from '@gandogames/shared/dto';
import { InnerFunction, PlayfabCtx, registerEndpoint } from '../..';
import { Game } from '../../games';
import { withRoomLock } from '../../lock';

function storage(gameId: GameId, player: GamePlayer, roomId?: string) {
	if (GAMES_CONFIG[gameId].category === 'room') {
		if (!roomId) throw new Error('Missing room id');
		const store = PlayfabCtx.roomGame(gameId);
		return { key: roomId, read: () => store.get(roomId), save: (state: GameState) => store.upsert(roomId, state) };
	}
	if (roomId) throw new Error('Unexpected room id');
	const store = PlayfabCtx.singlePlayerGame(player.entityId);
	return {
		key: 'single/' + player.entityId + '/' + gameId,
		read: () => store.get(gameId),
		save: (state: GameState) => store.upsert(gameId, state),
	};
}

function newGame(id: GameId, players: GamePlayer[]) {
	const game = Game.Factory(id, {} as GameState);
	game.initialize(players);
	return game;
}

const state: InnerFunction<typeof API.game.state> = async (body, _, notifier, player) => {
	const store = storage(body.gameId, player, body.roomId);
	const load = async () => {
		const saved = await store.read();
		if (saved) return Game.Factory(body.gameId, saved).getPublicState(player.id);
		if (body.roomId) return null;
		const game = newGame(body.gameId, [player]);
		await store.save(game.state);
		return game.getPublicState(player.id);
	};
	return body.roomId ? load() : withRoomLock(store.key, load);
};

const action: InnerFunction<typeof API.game.action> = async (body, _, notifier, player) => {
	const store = storage(body.gameId, player, body.roomId);
	return withRoomLock(store.key, async () => {
		const room = body.roomId ? await PlayfabCtx.rooms.get(body.roomId) : null;
		if (body.roomId && (room?.phase !== 'playing' || room.gameId !== body.gameId || !room.players.some(p => p.id === player.id)))
			throw new Error('No active game for this player');
		const saved = await store.read();
		if (!saved && body.roomId) throw new Error('Game not found');
		const game = saved ? Game.Factory(body.gameId, saved) : newGame(body.gameId, [player]);
		game.action(player, body.action, body.data);
		await store.save(game.state);
		const result = game.getPublicState(player.id);
		if (room) {
			await PlayfabCtx.rooms.upsert(room.id, room);
			notifier.gameStateUpdatedForAll(room, game);
			notifier.roomUpsert(room);
		} else notifier.gameStateUpdatedForPlayer(player.id, result);
		return result;
	});
};

const reset: InnerFunction<typeof API.game.reset> = async (body, _, notifier, player) => {
	const store = storage(body.gameId, player, body.roomId);
	return withRoomLock(store.key, async () => {
		const room = body.roomId ? await PlayfabCtx.rooms.get(body.roomId) : null;
		if (body.roomId && (!room || room.hostId !== player.id || room.gameId !== body.gameId))
			throw new Error('Only the host can reset this game');
		const game = newGame(body.gameId, room?.players ?? [player]);
		await store.save(game.state);
		if (room) {
			room.phase = 'waiting';
			await PlayfabCtx.rooms.upsert(room.id, room);
			notifier.gameStateUpdatedForAll(room, game);
			notifier.roomUpsert(room);
		} else notifier.gameStateUpdatedForPlayer(player.id, game.getPublicState(player.id));
		return game.getPublicState(player.id);
	});
};
registerEndpoint(API.game.state, state);
registerEndpoint(API.game.action, action);
registerEndpoint(API.game.reset, reset);
