import { API, GameId, GamePlayer, GAMES_CONFIG, GameState, RoomData } from '@gandogames/shared/dto';
import { InnerFunction, PlayfabCtx, registerEndpoint } from '../..';
import { Game } from '../../games';

async function getData(gameId: GameId, entityId: string, roomId?: string): Promise<[GameState | null, RoomData | null]> {
	const category = GAMES_CONFIG[gameId].category;
	if (category == 'room' && !roomId)
		throw new Error(`Missing room id`);
	if (category == 'single' && roomId)
		throw new Error(`Room id should not be provided`);

	const gamePlayFabEntity = PlayfabCtx.game[gameId];

	if (roomId) {
		return await Promise.all([
			gamePlayFabEntity.get(roomId!),
			PlayfabCtx.rooms.get(roomId!),
		]);
	}
	else {
		return [await gamePlayFabEntity.get(entityId), null];
	}
}

const gameStateInner: InnerFunction<typeof API.game.state> = async (body, params, _notifier, player) => {
	const gameId = params.gameId as GameId
	const [savedState, _] = await getData(gameId, player.entityId, body.roomId);
	if (!savedState) return null;
	const game = Game.Factory(gameId);
	game.state = savedState;
	return game.getPublicState(player.id);
};

const gameActionInner: InnerFunction<typeof API.game.action> = async (body, params, notifier, player) => {
	const gameId = params.gameId as GameId
	const [savedState, room] = await getData(gameId, player.entityId, body.roomId);
	const gamePlayFabEntity = PlayfabCtx.game[gameId];

	if (body.roomId) {
		if (!savedState || !room) throw new Error('Game not found');
	
		const game = Game.Factory(gameId);
		game.state = savedState;
		game.action(player, body.action, body.data);
	
		await Promise.all([
			gamePlayFabEntity.upsert(body.roomId!, game.state!),
			PlayfabCtx.rooms.upsert(body.roomId!, room),
		]);
	
		notifier.gameStateUpdatedForAll(room, game);
		notifier.roomUpsert(room);

		return game.getPublicState(player.id);
	}
	else {
		const savedState = await gamePlayFabEntity.get(player.entityId);
		if (!savedState) throw new Error('Game not found');

		const game = Game.Factory(gameId);
		game.state = savedState;
		game.action(player, body.action, body.data);

		await gamePlayFabEntity.upsert(player.entityId, game.state!);

		const publicState = game.getPublicState(player.id);
		notifier.gameStateUpdatedForPlayer(player.id, publicState);

		return publicState;
	}
};

const resetInner: InnerFunction<typeof API.game.reset> = async (body, params, notifier, player) => {
	const gameId = params.gameId as GameId;
	const [savedState, room] = await getData(gameId, player.entityId, body.roomId);

	const resetGame = async (players: GamePlayer[]) => {
		const game = Game.Factory(gameId);
		game.initialize(players);
		await PlayfabCtx.game[gameId].upsert(player.entityId, game.state!);
		return game;
	}
	
	if (body.roomId && room) {
		const game = await resetGame(room.players);
		// //TODO remove reset button for non host on the frontend
		//if (room.hostId !== player.id) throw new Error('You are not the host of this room');
		room.phase = 'waiting';
		await PlayfabCtx.rooms.upsert(body.roomId!, room);
		notifier.roomUpsert(room);
		return game.getPublicState(player.id);
	}
	else {
		const game = await resetGame([player]);

		const publicState = game.getPublicState(player.id);
		notifier.gameStateUpdatedForPlayer(player.id, publicState);

		return publicState;
	}
};

// game state is a safe read (QUERY), so it never takes the per-room lock;
// action and reset mutate through unsafe methods on a {roomId} route and are locked automatically.
registerEndpoint(API.game.state, gameStateInner);
registerEndpoint(API.game.action, gameActionInner);
registerEndpoint(API.game.reset, resetInner);
