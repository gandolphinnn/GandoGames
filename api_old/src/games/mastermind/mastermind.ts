import type { GamePlayer } from '@gandogames/shared/dto';
import { MASTERMIND_COLORS, MASTERMIND_CODE_LENGTH, MASTERMIND_MAX_ATTEMPTS, type MastermindGameState, type MastermindNoteChange, MastermindGuess } from '@gandogames/shared/mastermind';
import { Game } from '../game';
import { randomInt } from 'node:crypto';

interface StoredState extends MastermindGameState { secret?: MastermindGuess }

export class MastermindGame extends Game<StoredState> {
	constructor(state: StoredState) {
		super('mastermind', state);
		if (state.players?.length && !this.validGuess(state.secret)) this.initialize(state.players);
	}

	public override initialize(players: GamePlayer[]): void {
		const colors = [...MASTERMIND_COLORS];
		const secretCode = Array.from({ length: MASTERMIND_CODE_LENGTH }, () => colors.splice(randomInt(colors.length), 1)[0]);
		this.state = {
			players: players,
			currentPlayerIndex: 0,
			turns: [],
			notes: {},
			phase: 'playing',
			startedAt: new Date(),
			secret: secretCode,
		};
	}

	public override getPublicState(): MastermindGameState {
		const { secret, ...visible } = this.state;
		return visible.phase === 'ended' ? { ...visible, solution: secret } : visible;
	}

	private validGuess(value: unknown): value is MastermindGuess {
		return Array.isArray(value) && value.length === MASTERMIND_CODE_LENGTH &&
			value.every(color => MASTERMIND_COLORS.includes(color)) && new Set(value).size === value.length;
	}

	public override action(player: GamePlayer, action: string, data: any): StoredState {
		if (this.state.phase !== 'playing' || this.state.players[0]?.id !== player.id) return this.state;
		if (action === 'setNote') this.setNote(data);
		if (action === 'guess' && this.validGuess(data)) return this.guess(data);
		return this.state;
	}

	private setNote(data: MastermindNoteChange): void {
		const { color, note } = data as MastermindNoteChange;
		const notes = this.state.notes ??= {};
		if (note === null) {
			delete notes[color];
			return;
		}
		if (!note || typeof note !== 'object' || Array.isArray(note)) return;
		if (note.status === 'excluded') {
			if (!('position' in note)) notes[color] = { status: 'excluded' };
			return;
		}
		if (note.status !== 'safe') return;
		const position = note.position;
		if (position !== undefined) {
			if (!Number.isInteger(position) || position < 1 || position > MASTERMIND_CODE_LENGTH) return;
			for (const other of MASTERMIND_COLORS) {
				const existing = notes[other];
				if (other !== color && existing?.status === 'safe' && existing.position === position) return;
			}
		}
		notes[color] = position === undefined ? { status: 'safe' } : { status: 'safe', position };
	}

	private guess(guess: MastermindGuess): MastermindGameState {
		const secret = this.state.secret!;
		let blacks = 0;
		let whites = 0;

		const remainingSecret: MastermindGuess = [];
		const remainingAttempt: MastermindGuess = [];

		for (let i = 0; i < secret.length; i++) {
			if (secret[i] === guess[i]) {
				blacks++;
			} else {
				remainingSecret.push(secret[i]);
				remainingAttempt.push(guess[i]);
			}
		}

		for (const color of remainingAttempt) {
			const index = remainingSecret.indexOf(color);

			if (index !== -1) {
				whites++;
				remainingSecret.splice(index, 1);
			}
		}

		this.state.turns.push({
			guess: guess,
			result: {
				blacks,
				whites,
			},
		});
		if (blacks === MASTERMIND_CODE_LENGTH) this.state.winnerName = this.state.players[0].name;
		if (blacks === MASTERMIND_CODE_LENGTH || this.state.turns.length >= MASTERMIND_MAX_ATTEMPTS)
			this.state.phase = 'ended';
		return this.state;
	}
}
