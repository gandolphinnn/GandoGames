import { LangCode } from "./languages";

export type Theme = 'dark' | 'light';
export type IconType = 'profile'| 'luck' | 'cookie' | 'paw' | 'pizza' | 'bot';

export type PlayerType = 'guest' | 'user' | 'bot';
export type PlayerRole = 'admin' | 'moderator' | '';
export type ProviderId = 'google';

export const USERNAME_REGEX = /^[a-zA-Z0-9_-]{4,20}$/;

export interface LoginRequest {
	/** Username OR email */
	term: string;
	password: string;
}

export interface RegisterRequest {
	username: string;
	email: string;
	password: string;
}

export interface ProviderLoginRequest {
	idToken: string;
	provider: ProviderId;
	register?: boolean;
}

export interface GuestLoginRequest {
	customId: string;
}

/** The basic editable information for a player's profile */
export interface ProfileData {
	/** The display name for the player */
	name: string;
	theme: Theme;
	icon: IconType;
	language: LangCode;
}

/** Contains all public information about a game player */
export interface GamePlayer extends ProfileData {
	/** Master player account ID */
	id: string;
	/** Title player account ID */
	entityId: string;
	type: PlayerType;
	role: PlayerRole;
}

/** All information about the authenticated user visible just to them in the profile page */
export interface AuthResponse {
	player: GamePlayer;
	/** The username used as the player's identifier */
	username: string;
	email?: string;
	/** The list of connected providers the user has used to log in */
	providers?: ProviderId[];
	sessionTicket: string;
}

export type ProviderAddRequest = {
	idToken: string;
	provider: ProviderId;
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