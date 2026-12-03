import { Component, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { MastermindGameState } from '@gandogames/shared/mastermind';
import { GameComponent } from '@gandogames/lib/game-registry';

@Component({
	selector: 'gg-mastermind-game',
	standalone: true,
	imports: [TranslatePipe],
	templateUrl: './mastermind-game.component.html',
	styleUrl: './mastermind-game.component.scss',
})
export class MastermindGameComponent implements GameComponent<MastermindGameState> {

	public readonly gameState = input.required<MastermindGameState>();
	public readonly loading = input.required<boolean>();
	public readonly myPlayFabId = input.required<string>();
	public readonly gameAction = output<{ action: string; data?: unknown }>();
	public readonly playAgain = output<void>();
}
