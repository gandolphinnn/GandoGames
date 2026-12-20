import { computed, inject, Service } from '@angular/core';
import { API, GameActionRequest, GameId, GameState, GameRequest } from '@gandogames/shared/dto';
import { GAME_REGISTRY } from '@gandogames/lib/game-registry';
import { BackendService, UrlService } from '@gandogames/services';

@Service()
export class GameService {
	private readonly backend = inject(BackendService);
	private readonly url = inject(UrlService);

	public readonly allGames = Object.values(GAME_REGISTRY);
	public readonly roomGames = this.allGames.filter(game => game.category === 'room');
	public readonly singleGames = this.allGames.filter(game => game.category === 'single');

	public readonly id = computed(() => this.url.current().segments['gameId'] as GameId);
	public readonly info = computed(() => GAME_REGISTRY[this.id()]);

	public findGame(id: GameId) {
		return this.allGames.find((g) => g.id === id);
	}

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
