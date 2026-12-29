import { Component, computed, inject, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';
import { ToastService, AdminService, UserService } from '@gandogames/services';
import { RefreshableContentComponent } from '@gandogames/components';
import { DatePipe } from '@angular/common';
import { ModeratorGameState } from '@gandogames/shared/dto';

@Component({
	selector: 'gg-admin-rooms',
	host: { class: 'ion-page' },
	imports: [BASE_IMPORTS, RefreshableContentComponent, DatePipe],
	templateUrl: './admin-rooms.component.html',
	styleUrl: './admin-rooms.component.scss',
})
export class AdminRoomsComponent {
	private readonly admin = inject(AdminService);
	private readonly user = inject(UserService);
	private readonly toast = inject(ToastService);
	private readonly translate = inject(TranslateService);

	public readonly locale = this.user.locale;
	public readonly loading = signal(false);
	public readonly rooms = computed(() => this.admin.rooms().map(room => {
		const host = room.players.find(u => u.id === room.hostId);
		return {
			id: room.id,
			host: host?.name ?? room.hostId,
			game: room.gameId,
			phase: room.phase,
			lastUpdate: room.lastUpdate
		}
	}));

	public readonly games = computed(() => this.admin.games().map(game => {
		const lastUpdate = 'lastUpdate' in game && typeof game.lastUpdate === 'string' ? game.lastUpdate : game.startedAt;
		const gamePhase = (game as any)['gamePhase'];
		return {
			...game,
			startedAt: lastUpdate,
			phase: gamePhase,
		}
	}));

	public ngOnInit(): void {
		void this.fetchRooms();
	}
	
	public async fetchRooms(): Promise<void> {
		try {
			this.loading.set(true);
			await this.admin.loadRooms();
		} finally {
			this.loading.set(false);
		}
	}
	
	public async deleteRoom(roomId: string) {
		try {
			this.loading.set(true);
			await this.admin.deleteRoom(roomId);
		} finally {
			this.loading.set(false);
		}
	}
	
	public async deleteGame(game: ModeratorGameState) {
		try {
			this.loading.set(true);
			await this.admin.deleteGame(game);
		} finally {
			this.loading.set(false);
		}
	}

	public async deleteAllRooms() {
		try {
			this.loading.set(true);
			await Promise.all(
				this.rooms().map(r => this.admin.deleteRoom(r.id))
			);
		} finally {
			this.loading.set(false);
		}
	}

	public async deleteAllGames() {
		try {
			this.loading.set(true);
			await Promise.all(
				this.games().map(g => this.admin.deleteGame(g))
			);
		} finally {
			this.loading.set(false);
		}
	}
}