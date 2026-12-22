import type { GamePlayer } from '@gandogames/shared/dto';
import { type Card, Deck } from '@gandogames/shared/common/cards';
import { type PokerGameState, type HandRank, compareHandRanks, describeHand, evaluateHand, blindForElapsed, DEFAULT_BIG_BLIND, PokerPlayer, STARTING_BLINDS, BLINDS_DOUBLING_MINUTES } from '@gandogames/shared/poker';
import { Game } from '../game';

export class PokerGame extends Game<PokerGameState> {
	constructor(state: PokerGameState) {
		super('poker', state);
	}

	public override initialize(players: GamePlayer[]): void {
		const deck = new Deck().shuffle();
		this.state = {
			gamePhase: 'pre-flop',
			players: players.map(p => ({
				...p,
				chips: DEFAULT_BIG_BLIND * STARTING_BLINDS, // Set a default chip count
				cards: deck.draw(2),
				streetBet: 0,
				folded: false,
				hasActed: false,
				isAllIn: false,
			})),
			communityCards: [],
			deck: deck.draw(5),
			pot: 0,
			currentBet: 0,
			currentPlayerIndex: 0,
			dealerIndex: 0,
			startedAt: new Date(),
			blindLevel: 0,
			bigBlind: DEFAULT_BIG_BLIND,
			phase: 'playing',
		} as PokerGameState;
		this.startNewHand();
	}

	public override removePlayer(id: string): void {
		const s = this.state;
		const index = s.players.findIndex(p => p.id === id);
		if (index < 0) return;
		const betting = s.gamePhase !== 'showdown' && s.gamePhase !== 'game-over';
		if (betting) {
			s.players[index].folded = true;
			if (index === s.currentPlayerIndex || s.players.filter(p => !p.folded).length === 1)
				this.advanceAfterAction();
		}
		super.removePlayer(id);
		if (index <= s.dealerIndex) s.dealerIndex = (s.dealerIndex - 1 + s.players.length) % s.players.length;
	}

	public override getPublicState(playerId: string): PokerGameState {
		// Hole cards are revealed only at a *contested* showdown (more than one player still in).
		// An uncontested win — everyone else folded — is taken without showing, so the lone winner's
		// hand stays hidden. Folded hands are always mucked, even at a real showdown.
		const contestedShowdown = this.state.gamePhase === 'showdown' &&
			this.state.players.filter(p => !p.folded).length > 1;
		const players = this.state.players.map(p => {
			if (p.id === playerId) return p;
			if (contestedShowdown && !p.folded) return p;
			return { ...p, cards: [] as Card[] };
		});
		return { ...this.state, players, deck: [] };
	}

	public override action(player: GamePlayer, action: string, data: any): PokerGameState {

		if (action === 'next-hand') return this.applyNextHand();

		const isBettingPhase = ['pre-flop', 'flop', 'turn', 'river'].includes(this.state.gamePhase);
		if (!isBettingPhase) return this.state;
		if (this.state.players[this.state.currentPlayerIndex]?.id !== player.id) return this.state;

		switch (action) {
			case 'fold': return this.applyFold(player.id);
			case 'check': return this.applyCheck(player.id);
			case 'call': return this.applyCall(player.id);
			case 'raise': return this.applyRaise(player.id, data?.amount as number ?? this.state.bigBlind);
			case 'all-in': return this.applyAllIn(player.id);
			default: return this.state;
		}
	}

	private applyFold(playerId: string): PokerGameState {
		const state = this.state!;
		const player = state.players.find(p => p.id === playerId)!;
		player.folded = true;
		player.hasActed = true;
		this.advanceAfterAction();
		return state;
	}

	private applyCheck(playerId: string): PokerGameState {
		const state = this.state!;
		const player = state.players.find(p => p.id === playerId)!;
		if (player.streetBet !== state.currentBet) return state;
		player.hasActed = true;
		this.advanceAfterAction();
		return state;
	}

	private applyCall(playerId: string): PokerGameState {
		const state = this.state!;
		const player = state.players.find(p => p.id === playerId)!;
		const callAmount = Math.min(state.currentBet - player.streetBet, player.chips);
		if (callAmount <= 0) return state;
		player.chips -= callAmount;
		player.streetBet += callAmount;
		state.pot += callAmount;
		if (player.chips === 0) player.isAllIn = true;
		player.hasActed = true;
		this.advanceAfterAction();
		return state;
	}

	private applyRaise(playerId: string, raiseBy: number): PokerGameState {
		const state = this.state!;
		const player = state.players.find(p => p.id === playerId)!;
		const newTotalBet = state.currentBet + Math.max(raiseBy, state.bigBlind);
		const actualTotalBet = Math.min(newTotalBet, player.chips + player.streetBet);
		const toPut = actualTotalBet - player.streetBet;
		if (toPut <= 0 || toPut > player.chips) return state;
		player.chips -= toPut;
		player.streetBet = actualTotalBet;
		state.pot += toPut;
		state.currentBet = actualTotalBet;
		if (player.chips === 0) player.isAllIn = true;
		player.hasActed = true;
		for (const p of state.players) {
			if (p.id !== playerId && !p.folded && !p.isAllIn) p.hasActed = false;
		}
		this.advanceAfterAction();
		return state;
	}

	private applyAllIn(playerId: string): PokerGameState {
		const state = this.state!;
		const player = state.players.find(p => p.id === playerId)!;
		const toPut = player.chips;
		if (toPut <= 0) return state;
		player.chips = 0;
		player.streetBet += toPut;
		state.pot += toPut;
		player.isAllIn = true;
		player.hasActed = true;
		// Pushing past the current bet is a raise: everyone still in must act again. A short all-in
		// (stack below the call amount) only matches part of it — it must NOT lower the bet for others.
		if (player.streetBet > state.currentBet) {
			state.currentBet = player.streetBet;
			for (const p of state.players) {
				if (p.id !== playerId && !p.folded && !p.isAllIn) p.hasActed = false;
			}
		}
		this.advanceAfterAction();
		return state;
	}

	private applyNextHand(): PokerGameState {
		const state = this.state!;
		if (state.gamePhase !== 'showdown') return state;
		if (state.result) {
			const share = Math.floor(state.result.potAmount / state.result.winners.length);
			const remainder = state.result.potAmount % state.result.winners.length;
			for (let i = 0; i < state.result.winners.length; i++) {
				const p = state.players.find(q => q.id === state.result!.winners[i]);
				if (p) p.chips += share + (i === 0 ? remainder : 0);
			}
			state.pot = 0;
		}
		state.dealerIndex = (state.dealerIndex + 1) % state.players.length;
		state.players = state.players.filter(p => p.chips > 0);
		if (state.dealerIndex >= state.players.length) state.dealerIndex = 0;
		if (state.players.length <= 1) {
			state.gamePhase = 'game-over';
			state.winnerName = state.players[0]?.name;
		} else {
			this.startNewHand();
		}
		return state;
	}

	private advanceAfterAction(): void {
		const state = this.state!;
		const nonFolded = state.players.filter(p => !p.folded);
		if (nonFolded.length === 1) {
			state.result = { winners: [nonFolded[0]!.id], hands: {}, potAmount: state.pot };
			state.gamePhase = 'showdown';
			return;
		}
		if (this.isBettingRoundOver()) {
			this.advanceStreet();
		} else {
			this.moveToNextPlayer();
		}
	}

	private isBettingRoundOver(): boolean {
		const state = this.state!;
		const active = state.players.filter(p => !p.folded && p.chips > 0);
		return active.length === 0 ||
			active.every(p => p.isAllIn || (p.hasActed && p.streetBet === state.currentBet));
	}

	private moveToNextPlayer(): void {
		const state = this.state!;
		const n = state.players.length;
		let idx = state.currentPlayerIndex;
		for (let i = 1; i <= n; i++) {
			idx = (idx + 1) % n;
			const p = state.players[idx]!;
			if (!p.folded && !p.isAllIn && p.chips > 0) {
				state.currentPlayerIndex = idx;
				return;
			}
		}
	}

	private advanceStreet(): void {
		const state = this.state!;
		for (const p of state.players) { p.streetBet = 0; p.hasActed = false; }
		state.currentBet = 0;
		this.dealNextStreet();
		// Auto-run remaining streets if all active players are all-in
		while (['flop', 'turn', 'river'].includes(state.gamePhase)) {
			const canAct = state.players.filter(p => !p.folded && !p.isAllIn && p.chips > 0);
			if (canAct.length > 0) break;
			this.dealNextStreet();
		}
		if (['pre-flop', 'flop', 'turn', 'river'].includes(state.gamePhase)) {
			this.setFirstActorPostFlop();
		}
	}

	private dealNextStreet(): void {
		const state = this.state!;
		switch (state.gamePhase) {
			case 'pre-flop':
				state.communityCards = state.deck.splice(0, 3);
				state.gamePhase = 'flop';
				break;
			case 'flop':
				state.communityCards.push(state.deck.splice(0, 1)[0]);
				state.gamePhase = 'turn';
				break;
			case 'turn':
				state.communityCards.push(state.deck.splice(0, 1)[0]);
				state.gamePhase = 'river';
				break;
			case 'river':
				this.resolveShowdown();
				break;
		}
	}

	private setFirstActorPostFlop(): void {
		const state = this.state!;
		const n = state.players.length;
		for (let i = 1; i <= n; i++) {
			const idx = (state.dealerIndex + i) % n;
			const p = state.players[idx]!;
			if (!p.folded && !p.isAllIn && p.chips > 0) {
				state.currentPlayerIndex = idx;
				return;
			}
		}
	}

	private resolveShowdown(): void {
		const state = this.state!;
		const contenders = state.players.filter(p => !p.folded);
		const ranks = new Map<string, HandRank>();
		for (const p of contenders) {
			ranks.set(p.id, evaluateHand([...p.cards, ...state.communityCards]));
		}
		let bestRank: HandRank | null = null;
		for (const r of ranks.values()) {
			if (!bestRank || compareHandRanks(r, bestRank) > 0) bestRank = r;
		}
		const winners = contenders
			.filter(p => compareHandRanks(ranks.get(p.id)!, bestRank!) === 0)
			.map(p => p.id);
		const hands: Record<string, string> = {};
		for (const [id, r] of ranks) hands[id] = describeHand(r);
		state.result = { winners, hands, potAmount: state.pot };
		state.gamePhase = 'showdown';
	}

	private startNewHand(): void {
		const state = this.state!;
		const deck = new Deck().shuffle();
		for (const p of state.players) {
			p.cards = deck.draw(2);
			p.streetBet = 0;
			p.folded = false;
			p.hasActed = false;
			p.isAllIn = false;
		}
		state.deck = deck.draw(5);
		state.communityCards = [];
		state.pot = 0;
		state.result = undefined;
		const nPlayers = state.players.length;
		// Blinds escalate on a real-time clock: pick the level for how long the game's been running and
		// lock it in for this hand. Big blind = that level's; small blind is half of it (floored).
		const bigBlind = blindForElapsed(BLINDS_DOUBLING_MINUTES, Date.now() - new Date(state.startedAt).getTime());
		state.bigBlind = bigBlind;
		const smallBlind = bigBlind / 2;

		const smallBlindPlayerIndex = (state.dealerIndex + 1) % nPlayers;
		const bigBlindPlayerIndex = (state.dealerIndex + 2) % nPlayers;
		const smallBlindPlayer = state.players[smallBlindPlayerIndex]!;
		const bigBlindPlayer = state.players[bigBlindPlayerIndex]!;

		const autoBet = (blind: number, player: PokerPlayer) => {
			const amount = Math.min(blind, player.chips);
			player.chips -= amount;
			player.streetBet = amount;
			state.pot += amount;
			if (player.chips === 0) player.isAllIn = true;
		}
		autoBet(smallBlind, smallBlindPlayer);
		autoBet(bigBlind, bigBlindPlayer);

		state.currentBet = bigBlind;
		// Heads-up: dealer/SB acts first pre-flop; otherwise UTG (after BB) acts first
		state.currentPlayerIndex = nPlayers === 2 ?
			smallBlindPlayerIndex
			: (bigBlindPlayerIndex + 1) % nPlayers;
		state.gamePhase = 'pre-flop';
	}
}
