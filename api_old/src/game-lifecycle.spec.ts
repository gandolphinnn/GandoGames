import type { GamePlayer, RoomData, GameState } from '@gandogames/shared/dto';
import { MASTERMIND_MAX_ATTEMPTS, MastermindNote, type MastermindGameState } from '@gandogames/shared/mastermind';
import { PlayfabCtx } from '@gandogames/services';
import { MastermindGame } from './games/mastermind/mastermind';
import './functions/http/game';
import './functions/http/room';
import { registerEndpoint } from './index';

jest.mock('./index', () => ({
	registerEndpoint: jest.fn(),
	Game: jest.requireActual('./games').Game,
}));
jest.mock('./services/playfabCtx', () => ({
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
	const secret = ['red','green','blue','yellow'];
	const guesses = [['red','blue','purple','cyan'], ['green','red','blue','yellow']];
	Object.assign(saved!, { secret });
	await Promise.all(guesses.map(data => run('game_action', { ...body, action: 'guess', data })));
	const result = await run('game_state', body);
	expect(result.turns).toEqual([{ guess: guesses[0], result: { blacks: 1, whites: 1 } }, { guess: guesses[1], result: { blacks: 2, whites: 2 } }]);
	expect(result).not.toHaveProperty('secret');
	expect((await run('game_action', { ...body, action: 'guess', data: secret })).phase).toBe('ended');
});

it('ends an unsuccessful game after nine attempts', () => {
	const g = new MastermindGame({} as MastermindGameState);
	g.initialize([players[0]]);
	const secret = g.state.secret!;
	expect(new Set(secret).size).toBe(4);
	const guess = [...secret].reverse();
	for (let i = 0; i < MASTERMIND_MAX_ATTEMPTS; i++) g.action(players[0], 'guess', guess);
	expect(g.getPublicState().solution).toEqual(secret);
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

it('persists Mastermind notes independently of guesses and clears them on reset', async () => {
	const body = { gameId: 'mastermind' };
	const update = (color: string, note: MastermindNote | null, player = players[0]) =>
		run('game_action', { ...body, action: 'setNote', data: { color, note } }, player);
	const safe: MastermindNote = { status: 'safe', position: 2 };
	await update('red', safe);
	await update('blue', { status: 'excluded' });
	await update('green', safe);
	await update('cyan', { status: 'safe', position: 5 });
	await update('red', null, players[1]);
	const state = await run('game_state', body);
	expect(state.notes).toEqual({ red: safe, blue: { status: 'excluded' } });
	expect(state.turns).toEqual([]);
	expect(state).not.toHaveProperty('secret');
	await update('red', null);
	expect((await run('game_state', body)).notes).toEqual({ blue: { status: 'excluded' } });
	expect((await run('game_reset', body)).notes).toEqual({});
});
