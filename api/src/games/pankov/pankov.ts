import type { GamePlayer } from '@gandogames/shared/dto';
import { type PankovGameState, type RollValue, INITIAL_LIVES, PANKOV_VALUE, ROLL_VALUES, getRank, getValidDeclarations, rollPankovDices } from '@gandogames/shared/pankov';
import { Game } from '../game';
import { PankovBot } from './pankov-bot';

export class PankovGame extends Game<PankovGameState> {
	constructor(state: PankovGameState) {
		super('pankov', state);
	}

	public override initialize(players: GamePlayer[]): void {
		const firstPlayerToGo = Math.floor(Math.random() * players.length);
		this.state = {
			gamePhase: 'turn-start',
			players: players.map(p => ({ ...p, lives: INITIAL_LIVES })),
			currentPlayerIndex: firstPlayerToGo,
			previousTurn: null,
			currentRoll: null,
			pankovStreak: 0,
			phase: 'playing',
		} as PankovGameState;

		this.botAction();
	}

	public override removePlayer(id: string): void {
		const s = this.state;
		const index = s.players.findIndex(p => p.id === id);
		if (index < 0) return;
		const currentLeft = s.currentPlayerIndex === index;
		super.removePlayer(id);
		const alive = s.players.filter(p => p.lives > 0);
		if (alive.length <= 1) {
			s.gamePhase = 'game-over';
			s.winnerName = alive[0]?.name;
			return;
		}
		if (s.previousTurn?.playerIndex === index || s.revealResult?.loserIndex === index || (currentLeft && s.gamePhase === 'rolled')) {
			s.previousTurn = null;
			s.currentRoll = null;
			s.revealResult = undefined;
			s.pankovStreak = 0;
			s.gamePhase = 'turn-start';
		}
		if (s.previousTurn && s.previousTurn.playerIndex > index) s.previousTurn.playerIndex--;
		if (s.revealResult && s.revealResult.loserIndex > index) s.revealResult.loserIndex--;
		if (currentLeft && s.players[s.currentPlayerIndex].lives <= 0) s.currentPlayerIndex = this.nextAliveIndex(s.currentPlayerIndex);
		if (s.gamePhase === 'turn-start') this.botAction();
	}

	public override getPublicState(playerId: string): PankovGameState {
		if (!this.state.players) throw new Error('Game not initialized');
		const currentPlayer = this.state.players[this.state.currentPlayerIndex];
		const state: PankovGameState = {
			...this.state,
			currentRoll: currentPlayer?.id === playerId ? this.state.currentRoll : null,
		};
		if (state.previousTurn) state.previousTurn = { ...state.previousTurn, actualRoll: null };
		return state;
	}

	public override action(player: GamePlayer, action: string, data: any): PankovGameState {
		if (!this.state.players) throw new Error('Game not initialized');
		if (action === 'roll') return this.applyRoll(player.id);
		if (action === 'declare') return this.applyDeclare(player.id, data?.declaration as RollValue);
		if (action === 'challenge') return this.applyChallenge(player.id);
		if (action === 'continue') return this.applyContinue();
		return this.state;
	}

	private applyRoll(playerId: string): PankovGameState {
		const state = this.state!;
		if (state.gamePhase !== 'turn-start') return state;
		const current = state.players[state.currentPlayerIndex];
		if (!current || current.id !== playerId) return state;

		state.currentRoll = rollPankovDices();
		state.gamePhase = 'rolled';
		return state;
	}

	private applyDeclare(playerId: string, declaration: RollValue): PankovGameState {
		const state = this.state!;
		if (state.gamePhase !== 'rolled') return state;
		const current = state.players[state.currentPlayerIndex];
		if (!current || current.id !== playerId) return state;
		if (!(ROLL_VALUES as readonly number[]).includes(declaration)) return state;
		if (state.previousTurn !== null && getRank(declaration) < getRank(state.previousTurn.declaration)) return state;

		state.previousTurn = {
			playerIndex: state.currentPlayerIndex,
			declaration: declaration,
			actualRoll: state.currentRoll,
			beatedRoll: state.previousTurn?.declaration || null,
		};
		// Track the run of consecutive Pankov declarations that drives sudden-death stakes; any
		// lower declaration breaks it. (Once Pankov is declared, only Pankov can legally follow.)
		state.pankovStreak = declaration === PANKOV_VALUE ? state.pankovStreak + 1 : 0;
		state.currentRoll = null;
		state.currentPlayerIndex = this.nextAliveIndex(state.currentPlayerIndex);
		state.gamePhase = 'turn-start';

		return this.botAction();
	}

	private applyChallenge(playerId: string): PankovGameState {
		const state = this.state!;
		if (state.gamePhase !== 'turn-start') return state;
		if (state.previousTurn === null) return state;
		const current = state.players[state.currentPlayerIndex];
		if (!current || current.id !== playerId) return state;

		const wasLying = getRank(state.previousTurn.declaration) !== getRank(state.previousTurn!.actualRoll!);
		const loserIndex = wasLying ? state.previousTurn.playerIndex : state.currentPlayerIndex;
		// Sudden death: a wrong challenge during a Pankov run costs increasing amounts for each consecutive Pankov.
		// Only the losing *challenger* pays it — a caught liar still loses one.
		let livesLost = 1;
		if (!wasLying && state.previousTurn.declaration === PANKOV_VALUE) {
			livesLost = state.pankovStreak;
		}
		state.players[loserIndex].lives = Math.max(0, state.players[loserIndex].lives - livesLost);
		state.revealResult = {
			declared: state.previousTurn.declaration,
			actual: state.previousTurn.actualRoll!,
			wasLying,
			loserIndex,
			livesLost,
		};
		state.gamePhase = 'result';
		return state;
	}

	private applyContinue(): PankovGameState {
		const state = this.state!;
		if (state.gamePhase !== 'result') return state;

		const alive = state.players.filter(p => p.lives > 0);
		if (alive.length <= 1) {
			state.gamePhase = 'game-over';
			state.winnerName = alive[0]?.name;
		} else {
			const loserIndex = state.revealResult!.loserIndex;
			const loser = state.players[loserIndex];
			state.currentPlayerIndex = loser.lives > 0 ? loserIndex : this.nextAliveIndex(loserIndex);
			state.previousTurn = null;
			state.currentRoll = null;
			state.pankovStreak = 0;
			state.revealResult = undefined;
			state.gamePhase = 'turn-start';
		}

		return this.botAction();
	}

	private nextAliveIndex(fromIndex: number): number {
		const state = this.state!;
		const numOfPlayers = state.players.length;
		let idx = (fromIndex + 1) % numOfPlayers;
		while (idx !== fromIndex && state.players[idx].lives === 0) {
			idx = (idx + 1) % numOfPlayers;
		}
		return idx;
	}

	// Returns the game state after performing the bot's action
	public botAction(): PankovGameState {
		const state = this.state!;

		if (!this.shouldBotPlay())
			return state;

		const bot = new PankovBot(state.players[state.currentPlayerIndex].id);
		if (state.previousTurn !== null && bot.isChallenging(state.previousTurn))
			return this.applyChallenge(bot.playerId);

		const roll = this.applyRoll(bot.playerId).currentRoll!;
		const validDeclarations = getValidDeclarations(state.previousTurn?.declaration || null);
		const mustLie = !validDeclarations.includes(roll);
		if (mustLie) {
			const lie = bot.lie(roll, validDeclarations);
			return this.applyDeclare(bot.playerId, lie);
		}

		const declaredRoll = bot.decideDeclaration(roll, validDeclarations);
		return this.applyDeclare(bot.playerId, declaredRoll);
	}
}