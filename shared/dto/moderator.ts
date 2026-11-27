import { GameId, GameState, RoomData } from ".";

export interface ModeratorGameState extends GameState {
	roomId: string;
	gameId: GameId;
}

export interface ModeratorRoomsListResponse {
	rooms: RoomData[],
	games: ModeratorGameState[],
}