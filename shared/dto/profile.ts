import { LangCode } from "./languages";

export type Theme = 'dark' | 'light';
export type IconType = 'profile'| 'luck' | 'cookie' | 'paw' | 'pizza' | 'bot';

export type PlayerType = 'guest' | 'user' | 'bot';
export type PlayerRole = 'admin' | 'moderator' | '';

export type ProviderId = 'google';

export const DISPLAY_NAME_MIN_LENGTH = 3;
export const DISPLAY_NAME_MAX_LENGTH = 25;

export const USERNAME_REGEX = /^[a-zA-Z0-9_-]{4,20}$/;

/** The basic editable information for a player's profile */
export interface PlayerData {
	/** The display name for the player */
	name: string;
	theme: Theme;
	icon: IconType;
	language: LangCode;
}

/** Contains all public information about a game player */
export interface Player extends PlayerData {
	/** Master player account ID */
	id: string;
	/** Title player account ID */
	entityId: string;
	/** The username used as the player's identifier */
	username?: string;
	email?: string;
	/** The list of connected providers the user has used to log in */
	providers?: ProviderId[];
	type: PlayerType;
	role: PlayerRole;
}

export type ProviderAddRequest = {
	provider: ProviderId;
	idToken: string;
} | {
	provider: 'credentials';
	username: string;
	email: string;
	password: string;
}

export interface ProviderAddResponse {
	username?: string;
	email?: string;
	providers: ProviderId[];
}