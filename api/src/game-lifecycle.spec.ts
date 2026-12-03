import type { GamePlayer, RoomData, GameState } from '@gandogames/shared/dto';
import { MastermindGame } from './games/mastermind/mastermind';
import type { MastermindGameState } from '@gandogames/shared/mastermind';
import './functions/http/game';
import './functions/http/room';
import { PlayfabCtx, registerEndpoint } from './index';

jest.mock('./index', () => ({
	registerEndpoint: jest.fn(),
	PlayfabCtx: { roomGame: jest.fn(), singlePlayerGame: jest.fn(), rooms: { get: jest.fn(), upsert: jest.fn() } },
}));

const players = ['A','B','C','D'].map(id => ({ id, entityId: 'entity-' + id, name: id, type: 'user' } as GamePlayer));
const notifier = { roomUpsert: jest.fn(), gameStateUpdatedForAll: jest.fn(), gameStateUpdatedForPlayer: jest.fn(), removeFromGroup: jest.fn() };
const run = (name: string, body: unknown, player = players[0]) => {
	const entry = (registerEndpoint as jest.Mock).mock.calls.find(([endpoint]) => endpoint.name === name)!;
	return entry[1](body, { roomId: 'room' }, notifier, player);
};
let room: RoomData;
let saved: GameState | null;
const store = {
	get: jest.fn(async () => structuredClone(saved)),
	upsert: jest.fn(async (_key: string, state: GameState) => { saved = structuredClone(state); }),
};
beforeEach(() => {
	saved = null;
	room = { id: 'room', gameId: 'pankov', hostId: 'A', players: [...players], phase: 'playing' } as RoomData;
	store.upsert.mockClear();
	(PlayfabCtx.rooms.get as jest.Mock).mockImplementation(async () => room);
	(PlayfabCtx.roomGame as jest.Mock).mockReturnValue(store);
	(PlayfabCtx.singlePlayerGame as jest.Mock).mockReturnValue(store);
});

it('resets the room under its own key and returns it to the lobby', async () => {
	await run('game_reset', { gameId: 'pankov', roomId: 'room' });
	expect(store.upsert).toHaveBeenCalledWith('room', expect.any(Object));
	expect(room.phase).toBe('waiting');
});

it('persists single-player reset and serializes simultaneous guesses', async () => {
	const body = { gameId: 'mastermind' };
	await run('game_reset', body);
	expect(PlayfabCtx.singlePlayerGame).toHaveBeenCalledWith('entity-A');
	expect(store.upsert).toHaveBeenCalledWith('mastermind', expect.any(Object));
	Object.assign(saved!, { secret: '1122' });
	await Promise.all(['1211','2112'].map(data => run('game_action', { ...body, action: 'guess', data })));
	const result = await run('game_state', body);
	expect(result.turns).toEqual([{ guess: '1211', exact: 1, misplaced: 2 }, { guess: '2112', exact: 2, misplaced: 2 }]);
	expect(result).not.toHaveProperty('secret');
	expect((await run('game_action', { ...body, action: 'guess', data: '1122' })).phase).toBe('ended');
});

it('ends an unsuccessful game after ten attempts', () => {
	const g = new MastermindGame({} as MastermindGameState);
	g.initialize([players[0]]);
	g.state.secret = '6666';
	for (let i=0; i<10; i++) g.action(players[0], 'guess', '1111');
	expect(g.getPublicState().solution).toBe('6666');
	expect(() => g.action(players[0], 'guess', '6666')).toThrow();
});

it('returns a two-player room to the lobby on departure', async () => {
	room.players = players.slice(0,2);
	await run('room_leave', {});
	expect(room.phase).toBe('waiting');
	expect(room.hostId).toBe('B');
});

it.each([['A','B'], ['B','C'], ['D','B']])('preserves turn order after %s leaves', async (leaving, next) => {
	await run('game_reset', { gameId: 'pankov', roomId: 'room' });
	room.phase = 'playing';
	saved!.currentPlayerIndex = 1;
	await run('room_leave', {}, players.find(p => p.id === leaving)!);
	expect(saved!.players[saved!.currentPlayerIndex].id).toBe(next);
});
