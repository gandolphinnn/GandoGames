import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { GameShellComponent } from './game-shell.component';
import { GameService, SignalRService, UserService } from '@gandogames/services';
import type { GameState } from '@gandogames/shared/dto';

describe('GameShellComponent initial state', () => {
	it('keeps a room update received while the initial request is pending', async () => {
		const updates = new Subject<{ roomId: string; state: GameState }>();
		let finish!: (state: GameState) => void;
		const initial = new Promise<GameState>(resolve => { finish = resolve; });
		TestBed.configureTestingModule({
			imports: [GameShellComponent],
			providers: [
				{ provide: SignalRService, useValue: { events: { gameStateUpdated: updates } } },
				{ provide: GameService, useValue: { getGameState: () => initial } },
				{ provide: UserService, useValue: { user: () => null } },
			],
		}).overrideComponent(GameShellComponent, { set: { template: '', imports: [] } });
		const fixture = TestBed.createComponent(GameShellComponent);
		fixture.componentRef.setInput('gameId', 'pankov');
		fixture.componentRef.setInput('roomId', 'r');
		const pending = fixture.componentInstance.ngOnInit();
		const recent = { currentPlayerIndex: 1 } as GameState;
		updates.next({ roomId: 'r', state: recent });
		finish({ currentPlayerIndex: 0 } as GameState);
		await pending;
		expect(fixture.componentInstance.gameState()).toBe(recent);
	});
});
