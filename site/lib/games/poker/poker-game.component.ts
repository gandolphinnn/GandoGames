import { Component, computed, DestroyRef, effect, inject, input, output, signal, untracked } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { IonButton } from '@ionic/angular';
import { BLINDS_DOUBLING_MINUTES, type Card, type PokerGameState, type PokerPlayer } from '@gandogames/shared/dto';
import { describeHand, evaluateHand } from '@gandogames/shared/poker'; //TODO move this to dto
import { GameComponent } from '@gandogames/lib/game-registry';
import { buildTableSeats, GameTableComponent, GameTableSeatDef, TableSeat } from '@gandogames/lib/common/game-table';
import { FrenchCardComponent } from '@gandogames/lib/common/french-card';
import { PlayerAvatarComponent } from '@gandogames/components';
import { ToastService } from '@gandogames/services';

/** Seconds each street lingers before the next one is revealed during an all-in run-out. */
const REVEAL_DELAY_MS = 2000;

@Component({
	selector: 'gg-poker-game',
	imports: [FrenchCardComponent, GameTableComponent, GameTableSeatDef, PlayerAvatarComponent, IonButton, TranslatePipe],
	templateUrl: './poker-game.component.html',
	styleUrl: './poker-game.component.scss',
})
export class PokerGameComponent implements GameComponent<PokerGameState> {
	public readonly gameState = input.required<PokerGameState>();
	public readonly loading = input.required<boolean>();
	public readonly myPlayFabId = input.required<string>();
	public readonly gameAction = output<{ action: string; data?: unknown }>();
	public readonly playAgain = output<void>();

	private readonly toast = inject(ToastService);
	private readonly translate = inject(TranslateService);

	protected readonly myPlayer = computed(() => {
		const gs = this.gameState();
		const me = this.myPlayFabId();
		if (!gs || !me) return null;
		return gs.players.find(p => p.id === me) ?? null;
	});

	protected readonly isMyTurn = computed(() => {
		const gs = this.gameState();
		const me = this.myPlayFabId();
		if (!gs || !me) return false;
		return gs.players[gs.currentPlayerIndex]?.id === me;
	});

	protected readonly currentPlayer = computed(() => {
		const gs = this.gameState();
		if (!gs) return null;
		return gs.players[gs.currentPlayerIndex] ?? null;
	});

	/** True during the betting streets — when opponents are holding hidden hole cards. */
	protected readonly isBettingPhase = computed(() => {
		const phase = this.gameState()?.gamePhase;
		return phase === 'pre-flop' || phase === 'flop' || phase === 'turn' || phase === 'river';
	});

	/** Seat ring: only the seated players, me rotated to bottom-centre — no empty seats in-game. */
	protected readonly seats = computed<TableSeat[]>(() => {
		const gs = this.gameState();
		if (!gs) return [];
		const currentId = gs.players[gs.currentPlayerIndex]?.id;
		const dealerId = gs.players[gs.dealerIndex]?.id;
		const active = gs.gamePhase !== 'game-over';
		return buildTableSeats(gs.players, this.myPlayFabId(), gs.players.length, p => ({
			isCurrentTurn: active && p.id === currentId,
			isDealer: p.id === dealerId,
			faded: p.folded,
		}));
	});

	/** Narrow a seat's player back to the poker shape (`buildTableSeats` preserves the object). */
	protected seatPlayer(seat: TableSeat): PokerPlayer | null {
		return seat.player as PokerPlayer | null;
	}

	protected readonly canCheck = computed(() => {
		const gs = this.gameState();
		const me = this.myPlayer();
		if (!gs || !me) return false;
		return me.streetBet === gs.currentBet;
	});

	protected readonly callAmount = computed(() => {
		const gs = this.gameState();
		const me = this.myPlayer();
		if (!gs || !me) return 0;
		return Math.min(gs.currentBet - me.streetBet, me.chips);
	});

	protected readonly minTotal = computed(() => this.gameState().currentBet + this.bigBlind());
	protected readonly maxTotal = computed(() => {
		const me = this.myPlayer();
		return me ? me.chips + me.streetBet : 0;
	});
	private readonly selectedTotal = signal(0);
	protected readonly raiseTotal = computed(() => Math.min(this.maxTotal(), Math.max(this.minTotal(), this.selectedTotal())));

	protected selectTotal(total: number): void {
		this.selectedTotal.set(Math.min(this.maxTotal(), Math.max(this.minTotal(), total)));
	}

	// ── Blinds & escalation clock ────────────────────────────────────────────────

	private readonly destroyRef = inject(DestroyRef);
	/** Ticks once a second so the blind countdown stays live between game-state updates. */
	private readonly now = signal(Date.now());

	protected readonly bigBlind = computed(() => this.gameState()!.bigBlind);
	protected readonly showBigBlinds = signal(false);

	protected toggleUnits(): void {
		this.showBigBlinds.update(enabled => !enabled);
	}

	protected displayAmount(chips: number): string {
		const locale = this.translate.currentLang() || undefined;
		if (this.showBigBlinds() && this.bigBlind() > 0) {
			return (chips / this.bigBlind()).toLocaleString(locale, { maximumFractionDigits: 2 }) + ' BB';
		}
		return chips.toLocaleString(locale);
	}


	/** Milliseconds left on the current level, or null when the level is terminal (no next increase). */
	private readonly blindCountdownMs = computed<number | null>(() => {
		const gs = this.gameState();
		if (!BLINDS_DOUBLING_MINUTES || !gs?.startedAt)
			return null;
		const nextDoubling = new Date(gs.startedAt).getTime() + (BLINDS_DOUBLING_MINUTES * 60_000);
		return nextDoubling - this.now();
	});

	/** "4:32"-style time to the next level; null when terminal or the timer has already elapsed. */
	protected readonly blindCountdownLabel = computed<string | null>(() => {
		const ms = this.blindCountdownMs();
		if (ms === null || ms <= 0) return null;
		const total = Math.ceil(ms / 1000);
		const m = Math.floor(total / 60);
		const s = total % 60;
		return `${m}:${s.toString().padStart(2, '0')}`;
	});

	/** The current level's time is up; blinds go up when the next hand deals. */
	protected readonly blindsUpNextHand = computed(() => {
		const ms = this.blindCountdownMs();
		return ms !== null && ms <= 0;
	});

	// ── All-in run-out reveal ──────────────────────────────────────────────────
	// The server runs out an all-in board instantly (jumping to showdown with all five cards). We reveal
	// those cards one street at a time on the client so the board isn't dumped all at once.

	/** How many community cards are currently shown (drives the staggered all-in reveal). */
	private readonly revealCount = signal(0);

	/** Community cards visible right now — capped by the reveal animation. */
	protected readonly displayedCommunity = computed<Card[]>(() => {
		const gs = this.gameState();
		return gs ? gs.communityCards.slice(0, this.revealCount()) : [];
	});

	/** True once every dealt community card is shown (i.e. the run-out finished). */
	protected readonly revealComplete = computed(() => {
		const gs = this.gameState();
		return !gs || this.revealCount() >= gs.communityCards.length;
	});

	/** Five community slots: the shown card, or null while still face down / not yet revealed. */
	protected readonly communitySlots = computed((): (Card | null)[] => {
		const dealt = this.displayedCommunity();
		return Array.from({ length: 5 }, (_, i) => dealt[i] ?? null);
	});

	protected readonly showdownPlayers = computed(() => {
		const gs = this.gameState();
		if (!gs || gs.gamePhase !== 'showdown') return [];
		return gs.players.filter(p => !p.folded);
	});

	/** An uncontested win: everyone else folded, so the lone winner takes the pot without showing. */
	protected readonly wonByFold = computed(() => {
		const gs = this.gameState();
		return gs?.gamePhase === 'showdown' && this.showdownPlayers().length === 1;
	});

	// ── Insights ────────────────────────────────────────────────────────────────

	/** True on the flop/turn/river — community cards are out, so we can show the "your hand" hint. */
	private readonly boardRevealed = computed(() => {
		const phase = this.gameState()?.gamePhase;
		const community = this.gameState()?.communityCards ?? [];
		return (phase === 'flop' || phase === 'turn' || phase === 'river') && community.length >= 3;
	});

	/** The player's best current hand once the flop is out, e.g. "Two Pair: K & Q" (shown during betting). */
	protected readonly myCombo = computed(() => {
		const gs = this.gameState();
		const me = this.myPlayer();
		if (!gs || !me || me.folded || me.cards.length < 2 || !this.boardRevealed()) return null;
		// The legacy evaluator represents a ten as "10" while the API uses "T".
		return describeHand(evaluateHand([...me.cards, ...gs.communityCards].map(({ suit, rank }) => ({
			suit, rank: rank === 'T' ? '10' : rank
		}))));
	});
	
	protected readonly someoneAllIn = computed<boolean>(() => {
		const gs = this.gameState();
		if (!gs) return false;
		return gs.players.some(p => !p.folded && p.isAllIn);
	});

	/**
	 * Tabled contenders in an all-in showdown — the only situation win % is shown. Empty unless the hand
	 * reached showdown with 2+ still-in players, at least one all-in, and their cards revealed.
	 */
	protected readonly allInContenders = computed<PokerPlayer[]>(() => {
		const gs = this.gameState();
		if (!gs || gs.gamePhase !== 'showdown') return [];
		const contenders = gs.players.filter(p => !p.folded);
		if (contenders.length < 2 || !contenders.some(p => p.isAllIn)) return [];
		if (contenders.some(p => p.cards.length < 2)) return [];
		return contenders;
	});

	protected readonly isAllInReveal = computed(() => this.allInContenders().length > 0);

	/** Live all-in win % per player id (whole numbers), recomputed as each street reveals. */
	protected readonly equityPercent = signal<Record<string, number>>({});


	constructor() {
		// Push the four inputs into the mounted game happens upstream; here we own the reveal + equity.

		// Progressive community reveal for all-in run-outs (one street every 2s); instant otherwise.
		effect(onCleanup => {
			const gs = this.gameState();
			if (!gs) { this.revealCount.set(0); return; }
			const target = gs.communityCards.length;
			const shown = untracked(() => this.revealCount());
			// Only an all-in showdown with cards still to reveal animates; everything else shows at once
			// (a betting street, a normal river showdown, a fold win, or a new hand resetting the board).
			const animate = gs.gamePhase === 'showdown' && this.allInContenders().length > 0 && target > shown;
			if (!animate) {
				this.revealCount.set(target);
				return;
			}
			// Reveal each remaining street 2s apart.
			const steps = [3, 4, 5].filter(b => b > shown && b <= target);
			let i = 0;
			let handle: ReturnType<typeof setTimeout>;
			const tick = (): void => {
				this.revealCount.set(steps[i]!);
				if (++i < steps.length) handle = setTimeout(tick, REVEAL_DELAY_MS);
			};
			handle = setTimeout(tick, REVEAL_DELAY_MS);
			onCleanup(() => clearTimeout(handle));
		});

		effect(() => {
			if (!this.isMyTurn()) this.selectedTotal.set(0);
		});

		// Tick the blind countdown every second; the game state only refreshes on actions, so the clock
		// must advance on its own between hands.
		const clock = setInterval(() => this.now.set(Date.now()), 1000);
		this.destroyRef.onDestroy(() => clearInterval(clock));
	}

	protected fold(): void { this.gameAction.emit({ action: 'fold' }); }
	protected check(): void { this.gameAction.emit({ action: 'check' }); }
	protected call(): void { this.gameAction.emit({ action: 'call' }); }
	protected raise(amount: number): void {
		const me = this.myPlayer();
		if (!me || me.chips <= 0 || amount < this.bigBlind()) return;
		if (amount < me.chips) return this.gameAction.emit({ action: 'raise', data: { amount } });
		// If the raise amount is equal to or greater than my chips, treat it as an all-in.
		this.allIn();
	}
	protected nextHand(): void { this.gameAction.emit({ action: 'next-hand' }); }

	protected async allIn(): Promise<void> {
		const me = this.myPlayer();
		if (!me || me.chips <= 0) return;
		this.gameAction.emit({ action: 'all-in' });
	}
}
