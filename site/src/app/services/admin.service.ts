import { inject, Service, signal } from '@angular/core';
import { API, ModeratorGameState, RoomData } from '@gandogames/shared/dto';
import { BackendService } from '@gandogames/services';

@Service()
export class AdminService {
	private readonly backend = inject(BackendService);
	
	public readonly rooms = signal<RoomData[]>([]);
	public readonly games = signal<ModeratorGameState[]>([]);

	public async loadRooms() {
		const response = await this.backend.call(API.moderator.rooms.list);
		this.rooms.set(response.rooms);
		this.games.set(response.games);
	}

	public async deleteRoom(roomId: string) {
		const response = await this.backend.call(API.moderator.rooms.delete, { params: { roomId } });
		this.rooms.set(response.rooms);
		this.games.set(response.games);
	}

	public async deleteGame(game: ModeratorGameState) {
		const response = await this.backend.call(API.moderator.rooms.game_delete, { body: { gameId: game.gameId}, params: { roomId: game.roomId }});
		this.rooms.set(response.rooms);
		this.games.set(response.games);
	}
}
