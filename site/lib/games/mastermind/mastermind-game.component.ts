import { Component, inject, input, OnChanges, output } from '@angular/core';
import { IonButton } from '@ionic/angular';
import { ToastService } from '@gandogames/services';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MASTERMIND_CODE_LENGTH, MASTERMIND_COLORS, MASTERMIND_MAX_ATTEMPTS, MastermindColor, MastermindGameState, type MastermindNote, type MastermindNoteChange } from '@gandogames/shared/mastermind';
import { GameComponent } from '@gandogames/lib/game-registry';

@Component({
	selector: 'gg-mastermind-game',
	standalone: true,
	imports: [TranslatePipe, IonButton],
	templateUrl: './mastermind-game.component.html',
	styleUrl: './mastermind-game.component.scss',
})
export class MastermindGameComponent implements GameComponent<MastermindGameState>, OnChanges {

	public readonly gameState = input.required<MastermindGameState>();
	public readonly loading = input.required<boolean>();
	public readonly myPlayFabId = input.required<string>();
	public readonly gameAction = output<{ action: string; data?: unknown }>();
	public readonly playAgain = output<void>();

	public readonly CODE_LENGTH = MASTERMIND_CODE_LENGTH;
	public readonly COLORS = MASTERMIND_COLORS;
	public readonly MAX_ATTEMPTS = MASTERMIND_MAX_ATTEMPTS;
	readonly feedbackSlots = Array.from({ length: this.CODE_LENGTH }, (_, slot) => slot);
	readonly symbols: Record<MastermindColor, string> = {
		red: 'fa-solid fa-heart', green: 'fa-solid fa-leaf', blue: 'fa-solid fa-diamond',
		yellow: 'fa-solid fa-star', purple: 'fa-solid fa-moon', cyan: 'fa-solid fa-droplet',
	};

	readonly attemptSlots = Array.from(
		{ length: this.MAX_ATTEMPTS },
		(_, i) => i
	);

	selectedColors: (MastermindColor | null)[] = this.feedbackSlots.map(() => null);
	private history: (MastermindColor | null)[][] = [];
	activeSlot: number | null = null;

	private readonly toast = inject(ToastService);
	private readonly translate = inject(TranslateService);
	private gameStamp = '';

	ngOnChanges(): void {
		const stamp = String(this.gameState().startedAt);
		if (stamp === this.gameStamp) return;
		this.gameStamp = stamp;
		this.selectedColors = this.feedbackSlots.map(() => null);
		this.history = [];
		this.activeSlot = null;
	}

	positionOf(color: MastermindColor): number | undefined {
		const note = this.gameState().notes?.[color];
		return note?.status === 'safe' ? note.position : undefined;
	}

	availablePosition(color: MastermindColor, position: number): boolean {
		return Number.isInteger(position) && position >= 1 && position <= this.CODE_LENGTH &&
			!this.COLORS.some(other => other !== color && this.positionOf(other) === position);
	}

	setNote(color: MastermindColor, value: string): void {
		this.saveNote(color, value === 'safe' || value === 'excluded' ? { status: value } : null);
	}

	setPosition(color: MastermindColor, position: number): void {
		if (this.gameState().notes?.[color]?.status !== 'safe') return;
		if (position === 0) this.saveNote(color, { status: 'safe' });
		else if (this.availablePosition(color, position)) this.saveNote(color, { status: 'safe', position });
	}

	private saveNote(color: MastermindColor, note: MastermindNote | null): void {
		if (this.loading() || this.gameState().phase !== 'playing') return;
		const data: MastermindNoteChange = { color, note };
		this.gameAction.emit({ action: 'setNote', data });
	}

	async newGame(): Promise<void> {
		if (this.loading()) return;
		if (this.gameState().phase === 'playing') {
			const message = this.translate.instant('GAME.MASTERMIND.NEW_CONFIRM');
			if (!await this.toast.yesNo(message).result) return;
		}
		this.playAgain.emit();
	}

	get complete(): boolean { return !this.selectedColors.includes(null); }
	get canUndo(): boolean { return this.history.length > 0; }

	selectSlot(slot: number): void {
		if (this.loading()) return;
		const from = this.activeSlot;
		if (from === slot) {
			this.activeSlot = null;
		} else if (from === null || this.selectedColors[from] === null) {
			this.activeSlot = slot;
		} else {
			const colors = [...this.selectedColors];
			[colors[from], colors[slot]] = [colors[slot], colors[from]];
			this.updateGuess(colors);
		}
	}

	selectColor(color: MastermindColor): void {
		if (this.loading() || this.selectedColors.includes(color)) return;
		const slot = this.activeSlot ?? this.selectedColors.indexOf(null);
		if (slot < 0) return;
		const colors = [...this.selectedColors];
		colors[slot] = color;
		this.updateGuess(colors);
	}

	private updateGuess(colors: (MastermindColor | null)[]): void {
		this.history.push(this.selectedColors);
		this.selectedColors = colors;
		this.activeSlot = null;
	}

	undo(): void {
		const previous = this.history.pop();
		if (previous) this.selectedColors = previous;
		this.activeSlot = null;
	}

	submitAttempt(): void {
		const guess = this.selectedColors;
		if (this.loading() || this.gameState().phase !== 'playing' || !guess.every(color => color !== null)) return;
		this.gameAction.emit({ action: 'guess', data: [...guess] });
		this.selectedColors = this.feedbackSlots.map(() => null);
		this.history = [];
		this.activeSlot = null;
	}
}
