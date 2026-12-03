import type { GameState } from '../dto';

export const MAX_ATTEMPTS = 10;
export interface MastermindTurn {
	guess: string;
	exact: number;
	misplaced: number;
}
export interface MastermindGameState extends GameState {
	turns: MastermindTurn[];
	solution?: string;
}
