import { GamePlayer, GameState, GameId, GAMES_CONFIG, GameConfig, ErrorCode } from '@gandogames/shared/dto';

export abstract class Game<TState extends GameState = GameState> {
	public config: GameConfig;
	protected constructor(public name: GameId, public state: TState) {
		this.config = GAMES_CONFIG[name];
	}

	public abstract initialize(players: GamePlayer[]): void;
	public abstract getPublicState(requestingPlayerId: string): TState;
	public abstract action(player: GamePlayer, action: string, data: any): TState;

	public removePlayer(id: string): void {
		const state = this.state;
		const index = state.players.findIndex(p => p.id === id);
		if (index < 0) return;
		state.players.splice(index, 1);
		if (index < state.currentPlayerIndex) state.currentPlayerIndex--;
		if (state.currentPlayerIndex >= state.players.length) state.currentPlayerIndex = 0;
	}

	protected shouldBotPlay() {
		const state = this.state!;
		const supportsBots = GAMES_CONFIG[this.name].supportsBots;
		return supportsBots && state.players[state.currentPlayerIndex].type === 'bot';
	}

	public static Factory: <TState extends GameState = GameState>(name: GameId, state: TState) => Game = (_type, _state) => {
		// Not implemented because it will be overridden in @api/src/games
		throw new Error(ErrorCode.NotImplemented);
	};
}
