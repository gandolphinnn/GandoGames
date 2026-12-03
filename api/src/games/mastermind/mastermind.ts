import { randomInt } from 'node:crypto';
import type { GamePlayer } from '@gandogames/shared/dto';
import { MAX_ATTEMPTS, type MastermindGameState } from '@gandogames/shared/mastermind';
import { Game } from '../game';

interface StoredState extends MastermindGameState { secret?: string }

export class MastermindGame extends Game<StoredState> {
	constructor(state: StoredState) {
		super('mastermind', state);
		// Old placeholder games had no secret and their scores cannot be recovered.
		if (state.players?.length && !state.secret) this.initialize(state.players);
	}
	public initialize(players: GamePlayer[]): void {
		this.state = { players, currentPlayerIndex: 0, turns: [], phase: 'playing', startedAt: new Date(),
			secret: Array.from({ length: 4 }, () => randomInt(1, 7)).join('') };
	}
	public getPublicState(): MastermindGameState {
		const { secret, ...visible } = this.state;
		return visible.phase === 'ended' ? { ...visible, solution: secret } : visible;
	}
	public action(player: GamePlayer, action: string, data: unknown): StoredState {
		if (action !== 'guess' || this.state.phase !== 'playing' || this.state.players[0]?.id !== player.id)
			throw new Error('Invalid move');
		const guess = String(data);
		if (!/^[1-6]{4}$/.test(guess) || !['string', 'number'].includes(typeof data)) throw new Error('Expected four digits from 1 to 6');
		const secret = this.state.secret!;
		let exact = 0;
		const remaining = new Array<number>(7).fill(0);
		const unmatched: string[] = [];
		for (let i = 0; i < secret.length; i++) {
			if (guess[i] === secret[i]) exact++;
			else { remaining[Number(secret[i])]++; unmatched.push(guess[i]); }
		}
		let misplaced = 0;
		for (const digit of unmatched) {
			if (remaining[Number(digit)] > 0) { misplaced++; remaining[Number(digit)]--; }
		}
		this.state.turns.push({ guess, exact, misplaced });
		if (exact === 4) this.state.winnerName = player.name;
		if (exact === 4 || this.state.turns.length >= MAX_ATTEMPTS) this.state.phase = 'ended';
		return this.state;
	}
}
