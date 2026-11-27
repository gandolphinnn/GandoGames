import { GamePlayer, GameState, GameId, GAMES_CONFIG, GameConfig } from '@gandogames/shared/dto';

export abstract class Game<TState extends GameState = GameState> {

	public state: TState | null = null;
	public config: GameConfig;
	protected constructor(public name: GameId) {
		this.config = GAMES_CONFIG[name];
	}

	public abstract initialize(players: GamePlayer[]): void;
	public abstract getPublicState(requestingPlayerId: string): TState;
	public abstract action(player: GamePlayer, action: string, data: any): TState;
	/**
	 * @throws new Error('Not implemented'); if the game does not supports bot
	 */
	public abstract botAction(): TState;

	protected shouldBotPlay() {
		const state = this.state!;
		const supportsBots = GAMES_CONFIG[this.name].supportsBots;
		return supportsBots && state.players[state.currentPlayerIndex].type === 'bot';
	}

	public static Factory: (name: GameId) => Game = (_type) => {
		// Not implemented because it will be overridden in @api/src/games
		throw new Error('Not implemented');
	};
}
