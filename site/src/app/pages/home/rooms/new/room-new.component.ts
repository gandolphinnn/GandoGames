import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';
import { GAME_REGISTRY } from '@gandogames/lib/game-registry';
import { GameService, RoomService, UrlService } from '@gandogames/services';
import { GameId } from '@gandogames/shared/dto';

@Component({
	selector: 'gg-room-new',
	host: { class: 'ion-page' },
	imports: [...BASE_IMPORTS, RouterLink],
	templateUrl: './room-new.component.html',
	styleUrl: './room-new.component.scss',
})
export class RoomNewComponent {
	private readonly urlService = inject(UrlService);
	private readonly roomService = inject(RoomService);
	private readonly gameService = inject(GameService);

	public readonly roomGames = this.gameService.allGames.filter(game => game.category === 'room');
	public readonly selectedGameId = signal<GameId>(this.roomGames[0].id);
	public readonly loading = signal(false);

	public select(id: GameId): void {
		this.selectedGameId.set(id);
	}

	public async create(): Promise<void> {
		if (!this.selectedGameId()) return;
		try {
			this.loading.set(true);
			const room = await this.roomService.createRoom(this.selectedGameId());
			void this.urlService.buildState('play_room', { roomId: room.id }).navigate();
		} finally {
			this.loading.set(false);
		}
	}
}
