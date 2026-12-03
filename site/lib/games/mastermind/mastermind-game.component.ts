import { Component, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { MASTERMIND_CODE_LENGTH, MASTERMIND_COLORS, MASTERMIND_MAX_ATTEMPTS, MastermindColor, MastermindGameState } from '@gandogames/shared/mastermind';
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

	public readonly CODE_LENGTH = MASTERMIND_CODE_LENGTH;
	public readonly COLORS = MASTERMIND_COLORS;
	public readonly MAX_ATTEMPTS = MASTERMIND_MAX_ATTEMPTS;
	readonly feedbackSlots = [0, 1, 2, 3];

	readonly attemptSlots = Array.from(
		{ length: this.MAX_ATTEMPTS },
		(_, i) => i
	);

	selectedColors: MastermindColor[] = [];

	selectColor(color: MastermindColor): void {
		if (this.selectedColors.length >= this.CODE_LENGTH) return;
		if (this.gameState()!.turns.length >= this.MAX_ATTEMPTS) return;

		this.selectedColors = [...this.selectedColors, color];
	}

	removeLastColor(): void {
		this.selectedColors = this.selectedColors.slice(0, -1);
	}

	clearColors(): void {
		this.selectedColors = [];
	}

	submitAttempt(): void {
		if (this.loading() || this.gameState().phase !== 'playing' || this.selectedColors.length !== this.CODE_LENGTH) return;
		this.gameAction.emit({ action: 'guess', data: [...this.selectedColors]})
		this.clearColors();
	}
}
