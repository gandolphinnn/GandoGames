import { GamePlayer, GameState } from "../dto";

export type MastermindColor = 'red' | 'green' | 'blue' | 'yellow' | 'purple' | 'cyan';
export const MASTERMIND_CODE_LENGTH = 4;
export const MASTERMIND_COLORS: MastermindColor[] = ['red', 'green', 'blue', 'yellow', 'purple', 'cyan'];
export const MASTERMIND_MAX_ATTEMPTS = 9;

export type MastermindGuess = MastermindColor[];
export type MastermindResult = { blacks: number, whites: number };

export interface MastermindTurn {
	guess: MastermindGuess;
	result: MastermindResult;
}

export interface MastermindGameState extends GameState<GamePlayer> {
	turns: MastermindTurn[];
	solution?: MastermindGuess;
}
