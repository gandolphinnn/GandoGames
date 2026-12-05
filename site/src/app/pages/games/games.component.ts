import { Component, computed, inject } from '@angular/core';
import { GameId } from '@gandogames/shared/dto';
import { GameService, RoomService, UserService, UrlService } from '@gandogames/services';
import { GAME_REGISTRY } from '@gandogames/lib/game-registry';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';
import { RefreshableContentComponent } from '@gandogames/components';

@Component({
	selector: 'gg-games',
	host: { class: 'ion-page' },
	imports: [...BASE_IMPORTS, RefreshableContentComponent],
	templateUrl: './games.component.html',
	styleUrl: './games.component.scss',
})
export class GamesComponent {
	private url = inject(UrlService);
	public gameService = inject(GameService);

	private readonly rooms = inject(RoomService);
	private readonly auth = inject(UserService);
	protected readonly pokerCapacity = GAME_REGISTRY.poker.maxPlayers;
	protected readonly sections = [
		{ title: 'GAMES.TABLES', games: this.gameService.allGames.filter(game => game.category === 'room') },
		{ title: 'GAMES.SOLO', games: this.gameService.allGames.filter(game => game.category === 'single') },
	];
	protected readonly featured = computed(() => {
		const user = this.auth.user();
		if (!user) return undefined;
		return this.rooms.browsableRooms().find(room => room.gameId === 'poker' && room.phase === 'waiting'
			&& room.players.length < GAME_REGISTRY.poker.maxPlayers && !room.kickedPlayers?.includes(user.player.id));
	});
	public readonly fetchGames = async () => {
		if (this.auth.isLoggedIn()) await this.rooms.loadRooms();
	};

	public ionViewWillEnter() {
		return this.fetchGames();
	}

	protected openTable() {
		const room = this.featured();
		return room ? this.url.buildState('play_room', { roomId: room.id }).navigate() : this.play('poker');
	}

	public play(gameId: GameId) {
		const game = GAME_REGISTRY[gameId];
		switch(game.category) {
			case 'single': return this.url.buildState('play_game', { gameId: gameId }).navigate();
			case 'room': return this.url.buildState('rooms_list', { gameId: gameId }).navigate();
		}
	}
}
