import { Component, ComponentRef, computed, DestroyRef, effect, inject, input, output, signal, viewChild, ViewContainerRef } from '@angular/core';
import { outputToObservable, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { GameState, GameId } from '@gandogames/shared/dto';
import { GameComponent, GAME_REGISTRY } from '@gandogames/lib/game-registry';
import { SignalRService, UserService, GameService } from '@gandogames/services';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
	selector: 'gg-game-shell',
	imports: [TranslatePipe],
	template: `
		<div class="game-shell">
			@if (gameState()) {
				<ng-container #gameSlot />
			}
			@else {
				<div class="game-loading"><p>{{ 'COMMON.LOADING_GAME' | translate }}</p></div>
			}
	</div>
	`,
	styleUrl: './game-shell.component.scss',
})
export class GameShellComponent {
	public readonly gameId = input.required<GameId>();
	public readonly gameInfo = computed(() => GAME_REGISTRY[this.gameId()]);
	public readonly roomId = input<string>();

	private readonly gameSlot = viewChild('gameSlot', {
		read: ViewContainerRef
	});

	private readonly signalR = inject(SignalRService);
	private readonly gameService = inject(GameService);
	private readonly auth = inject(UserService);
	private readonly destroyRef = inject(DestroyRef);

	public readonly gameState = signal<GameState | null>(null);
	private readonly loading = signal(false);

	private readonly myPlayFabId = computed(
		() => this.auth.user()?.player.id ?? null
	);

	private readonly gameRef = signal<ComponentRef<GameComponent> | null>(null);

	public readonly gameAction = output<{ action: string; data?: unknown }>();

	constructor() {
		// Crea il componente dinamico quando gameState e ViewContainerRef sono disponibili
		effect(() => {
			const state = this.gameState();
			const slot = this.gameSlot();

			if (!state || !slot || this.gameRef()) return;

			const ref = slot.createComponent(
				this.gameInfo().component
			) as ComponentRef<GameComponent>;

			ref.setInput('gameState', state);
			ref.setInput('loading', this.loading());
			ref.setInput('myPlayFabId', this.myPlayFabId());

			outputToObservable(ref.instance.gameAction)
				.pipe(takeUntilDestroyed(this.destroyRef))
				.subscribe(({ action, data }) =>
					void this.sendAction(action, data)
				);

			outputToObservable(ref.instance.playAgain)
				.pipe(takeUntilDestroyed(this.destroyRef))
				.subscribe(() => void this.playAgain());

			this.gameRef.set(ref);
		});

		// Propaga gli aggiornamenti successivi degli input
		effect(() => {
			const ref = this.gameRef();
			if (!ref) return;

			ref.setInput('gameState', this.gameState()!);
			ref.setInput('loading', this.loading());
			ref.setInput('myPlayFabId', this.myPlayFabId());
		});
	}

	public async ngOnInit(): Promise<void> {
		this.signalR.events.gameStateUpdated
			.pipe(takeUntilDestroyed(this.destroyRef))
			.subscribe(({ roomId, state }) => {
				if ((roomId ?? undefined) === this.roomId()) {
					this.gameState.set(state);
				}
			});

		const state = await this.gameService.getGameState(
			this.gameId(),
			this.roomId()
		);

		if (this.gameState() === null) this.gameState.set(state);
	}

	private async sendAction(action: string, data?: unknown): Promise<void> {
		this.loading.set(true);

		try {
			const before = this.gameState();
			const next = await this.gameService.gameAction(
				this.gameId(),
				action,
				data,
				this.roomId()
			);
			if (next && this.gameState() === before) this.gameState.set(next);
		} finally {
			this.loading.set(false);
		}
	}

	private async playAgain(): Promise<void> {
		if (this.loading()) return;
		this.loading.set(true);
		try {
			const before = this.gameState();
			const next = await this.gameService.reset(this.gameId(), this.roomId());
			if (this.gameState() === before) this.gameState.set(next);
		} finally {
			this.loading.set(false);
		}
	}
}
