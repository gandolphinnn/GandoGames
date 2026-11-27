import { computed, inject, Service } from '@angular/core';
import { API, GameActionRequest, GameId, GameState, GameRequest, RoomData } from '@gandogames/shared/dto';
import { BackendService, SignalRService, UrlService, UserService } from '@gandogames/services';
import { GAME_REGISTRY } from '@gandogames/lib/game-registry';

@Service()
export class GameService {
	private readonly auth = inject(UserService);
	private readonly backend = inject(BackendService);
	private readonly signalR = inject(SignalRService);
	private readonly url = inject(UrlService);

	public readonly allGames = Object.values(GAME_REGISTRY);

	public readonly id = computed(() => this.url.current().segments['gameId'] as GameId);
	public readonly info = computed(() => GAME_REGISTRY[this.id()]);

	public getGameState(gameId: GameId, roomId?: string): Promise<GameState | null> {
		const request: GameRequest = { gameId, roomId };
		return this.backend.call(API.game.state, { body: request });
	}

	public gameAction(gameId: GameId, action: string, data?: unknown, roomId?: string): Promise<GameState | null> {
		const request: GameActionRequest = { gameId, roomId, action, data: data ?? null };
		return this.backend.call(API.game.action, { body: request });
	}

	public reset(gameId: GameId, roomId?: string) {
		const request: GameRequest = { gameId, roomId };
		return this.backend.call(API.game.reset, { body: request });
	}
}
