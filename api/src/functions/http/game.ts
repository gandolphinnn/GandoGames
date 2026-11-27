import { API, GameId, GamePlayer, GAMES_CONFIG, GameState, RoomData } from '@gandogames/shared/dto';
import { InnerFunction, PlayfabCtx, registerEndpoint } from '../..';
import { Game } from '../../games';

/** Fetch the game data from the PlayFab context. Also returns the room data if applicable */
async function getData(gameId: GameId, player: GamePlayer, roomId?: string): Promise<[GameState | null, RoomData | null]> {
	const category = GAMES_CONFIG[gameId].category;
	if (category == 'room' && !roomId)
		throw new Error(`Missing room id`);
	if (category == 'single' && roomId)
		throw new Error(`Room id should not be provided`);

	if (category == 'room') {
		return await Promise.all([
			PlayfabCtx.roomGame(gameId).get(roomId!),
			PlayfabCtx.rooms.get(roomId!),
		]);
	}
	else {
		const gameState = await PlayfabCtx.singlePlayerGame(player.entityId).get(gameId);
		if (gameState)
			return [gameState, null];

		const game = Game.Factory(gameId, {} as any);
		game.initialize([player]);
		return [game.state, null];
	}
}

const gameStateInner: InnerFunction<typeof API.game.state> = async (body, _params, _notifier, player) => {
	const [savedState, _] = await getData(body.gameId, player, body.roomId);
	if (!savedState) return null;
	const game = Game.Factory(body.gameId, savedState);
	return game.getPublicState(player.id);
};

const gameActionInner: InnerFunction<typeof API.game.action> = async (body, _params, notifier, player) => {
	const [savedState, room] = await getData(body.gameId, player, body.roomId);
	const game = Game.Factory(body.gameId, savedState!);
	
	if (game.config.category == 'room') {
		if (!savedState || !room) throw new Error('Game not found');
		
		game.state = savedState;
		game.action(player, body.action, body.data);
		
		await Promise.all([
			PlayfabCtx.roomGame(body.gameId).upsert(body.roomId!, game.state!),
			PlayfabCtx.rooms.upsert(body.roomId!, room),
		]);

		notifier.gameStateUpdatedForAll(room, game);
		notifier.roomUpsert(room);

		return game.getPublicState(player.id);
	}
	else {
		if (!savedState) throw new Error('Game not found');

		game.state = savedState;
		game.action(player, body.action, body.data);

		await PlayfabCtx.singlePlayerGame(player.entityId).upsert(body.gameId, game.state!);

		const publicState = game.getPublicState(player.id);
		notifier.gameStateUpdatedForPlayer(player.id, publicState);

		return publicState;
	}
};

const resetInner: InnerFunction<typeof API.game.reset> = async (body, _params, notifier, player) => {
	const [_, room] = await getData(body.gameId, player, body.roomId);

	const resetGame = async (players: GamePlayer[]) => {
		const game = Game.Factory(body.gameId, {} as any);
		game.initialize(players);
		await PlayfabCtx.roomGame(body.gameId).upsert(player.entityId, game.state!);
		return game;
	}
	
	if (body.roomId && room) {
		const game = await resetGame(room.players);
		room.phase = 'waiting';
		await PlayfabCtx.rooms.upsert(body.roomId!, room);
		notifier.gameStateUpdatedForAll(room, game);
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
