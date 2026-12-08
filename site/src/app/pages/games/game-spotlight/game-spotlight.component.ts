import { Component, computed, inject } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { GAME_REGISTRY } from '@gandogames/lib/game-registry';
import { RoomService, UrlService, UserService } from '@gandogames/services';

/*
This component should be a sort of dynamic carousel where suggested actions are shown, such as:
- promoting newly released games
- suggesting the user to play with a friend who is online at the moment
- promoting games that are currently being played by many people
Now it has poker hardcoded
*/

@Component({
	selector: 'gg-game-spotlight',
	imports: [TranslatePipe],
	templateUrl: './game-spotlight.component.html',
	styleUrl: './game-spotlight.component.scss',
})
export class GameSpotlightComponent {
	private readonly rooms = inject(RoomService);
	private readonly auth = inject(UserService);
	private readonly url = inject(UrlService);

	protected readonly pokerCapacity = GAME_REGISTRY.poker.maxPlayers;
	protected readonly featured = computed(() => {
		const user = this.auth.user();
		if (!user) return undefined;
		return this.rooms.browsableRooms().find(room => room.gameId === 'poker' && room.phase === 'waiting'
			&& room.players.length < this.pokerCapacity && !room.kickedPlayers?.includes(user.player.id));
	});

	protected openTable() {
		const room = this.featured();
		return room ? this.url.buildState('play_room', { roomId: room.id }).navigate() : this.url.buildState('rooms_list', { gameId: 'poker' }).navigate();
	}
}
