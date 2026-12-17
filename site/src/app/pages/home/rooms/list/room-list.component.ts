import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { GenerateRoomId, RoomData } from '@gandogames/shared/dto';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';
import { GAME_REGISTRY } from '@gandogames/lib/game-registry';
import { roomAccessOption } from '@gandogames/lib/room-access';
import { GameService, RoomService, UrlService } from '@gandogames/services';
import { RefreshableContentComponent } from '@gandogames/components';

@Component({
	selector: 'gg-room-list',
	host: { class: 'ion-page' },
	imports: [BASE_IMPORTS, RefreshableContentComponent],
	templateUrl: './room-list.component.html',
	styleUrl: './room-list.component.scss',
})
export class RoomListComponent implements OnInit {
	private readonly urlService = inject(UrlService);
	private readonly roomService = inject(RoomService);
	private readonly gameService = inject(GameService);

	public readonly generateRoomId = GenerateRoomId;
	protected readonly games = this.gameService.allGames.filter(game => game.category === 'room');
	public readonly browsableRooms = this.roomService.browsableRooms;
	public readonly loading = signal(false);
	public readonly joinCode = signal('');
	public readonly checkingCode = signal(false);

	protected readonly selectedGame = computed(() =>
		this.games.find(game => game.id === this.urlService.current().queryParams['gameId'])
	);

	public readonly filteredRooms = computed(() => {
		const selected = this.selectedGame();
		return this.browsableRooms().filter(room =>
			GAME_REGISTRY[room.gameId]?.category === 'room' && (!selected || room.gameId === selected.id)
		);
	});

	public readonly myRooms = computed(() => {
		const selected = this.selectedGame();
		return this.roomService.myRooms().filter(room =>
			GAME_REGISTRY[room.gameId]?.category === 'room' && (!selected || room.gameId === selected.id)
		);
	});

	protected selectGame(id: string): void {
		void this.urlService.buildState('rooms_list', id ? { gameId: id } : {}).navigate();
	}

	public gameLabel(id: string): string {
		return this.gameService.allGames.find((g) => g.id === id)?.title ?? '';
	}

	public gameIcon(id: string): string {
		return this.gameService.allGames.find((g) => g.id === id)?.icon ?? '';
	}

	public maxPlayers(id: string): number {
		return this.gameService.allGames.find((g) => g.id === id)?.maxPlayers ?? 0;
	}

	public playerNames(room: RoomData): string {
		return room.players.map((p) => p.name).join(', ');
	}

	/** Access badge metadata for a room; null for plain public rooms (no badge shown). */
	public accessBadge(room: RoomData): { icon: string; label: string } | null {
		const access = room.access ?? 'public';
		return access === 'public' ? null : roomAccessOption(access);
	}

	public onCodeInput(event: Event): void {
		this.joinCode.set((event.target as HTMLInputElement).value);
	}

	/** Verify the room exists (and is reachable by this player) before navigating; a closed room the
	 *  player isn't in resolves as "not found" on the server, so it can't be entered by code either. */
	public async joinByCode(): Promise<void> {
		const code = this.joinCode().trim().toUpperCase();
		if (!code || this.checkingCode()) return;
		this.checkingCode.set(true);
		try {
			await this.roomService.getRoom(code);
			void this.urlService.buildState('play_room', { roomId: code }).navigate();
		} finally {
			this.checkingCode.set(false);
		}
	}

	public ngOnInit(): void {
		void this.fetchRooms();
	}

	public readonly fetchRooms = async (): Promise<void> => {
		try {
			this.loading.set(true);
			await this.roomService.loadRooms();
		} finally {
			this.loading.set(false);
		}
	};

	public navigateToRoom(room: RoomData): void {
		void this.urlService.buildState('play_room', { roomId: room.id }).navigate();
	}

	public async goToCreate(): Promise<void> {
		const game = this.selectedGame();
		if (!game)
			return void this.urlService.buildState('rooms_new').navigate();

		const room = await this.roomService.createRoom(game.id);
		this.urlService.buildState('play_room', { roomId: room.id }).navigate();
	}
}
