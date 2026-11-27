import { Game } from './game';
import { MastermindGame } from './mastermind/mastermind';
import { MastermindGameState } from '@gandogames/shared/mastermind';
import { PankovGame } from './pankov/pankov';
import { PankovGameState } from '@gandogames/shared/pankov';
import { PokerGame } from './poker/poker';
import { PokerGameState } from '@gandogames/shared/poker';

Game.Factory = (type, state: unknown) => {
	switch (type) {
		case 'mastermind': return new MastermindGame(state as MastermindGameState);
		case 'pankov': return new PankovGame(state as PankovGameState);
		case 'poker': return new PokerGame(state as PokerGameState);
	}
};

export * from './game';
export * from './pankov/pankov';
export * from './poker/poker';
