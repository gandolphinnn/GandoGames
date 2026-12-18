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

export type MastermindNote = { status: 'excluded' } | { status: 'safe'; position?: number };
export interface MastermindNoteChange {
	color: MastermindColor;
	note: MastermindNote | null;
}

export type MastermindNotes = Partial<Record<MastermindColor, MastermindNote>>;
export interface MastermindGameState extends GameState<GamePlayer> {
	turns: MastermindTurn[];
	notes?: MastermindNotes;
	solution?: MastermindGuess;
}
