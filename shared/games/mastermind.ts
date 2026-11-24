import { GamePlayer, GameState } from "../dto";

// TODO
export type Colors =
'';

export type MastermindGuess = number
export type MastermindScore = number

export interface MastermindTurn {
	guess: MastermindGuess;
	score: MastermindScore;
}

export interface MastermindGameState extends GameState<GamePlayer> {
	turns: MastermindTurn[];
}