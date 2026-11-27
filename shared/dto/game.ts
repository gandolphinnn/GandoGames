import { GameId, GamePlayer } from ".";

/** The base data of a game that might not have started yet. */
export interface GameData<TPlayer extends GamePlayer = GamePlayer> {
	phase: 'waiting' | 'playing' | 'ended';
	players: TPlayer[];
}

/** The current state of a started game */
export interface GameState<TPlayer extends GamePlayer = GamePlayer> extends GameData<TPlayer> {
	currentPlayerIndex: number;
	startedAt: Date;
	winnerName?: string;
}

export interface GameRequest {
	gameId: GameId;
	roomId?: string;
}

export interface GameActionRequest extends GameRequest {
	action: string,
	data: any,
}