import { LangCode } from "./languages";

export type Theme = 'dark' | 'light';
export type IconType = 'profile'| 'luck' | 'cookie' | 'paw' | 'pizza' | 'bot';

export type PlayerType = 'guest' | 'user' | 'bot';
export type PlayerRole = 'admin' | 'moderator' | '';
export type ProviderId = 'google';

export const USERNAME_REGEX = /^[a-zA-Z0-9_-]{3,20}$/;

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

/** Profile preferences data */
export interface ProfileData {
	theme: Theme;
	icon: IconType;
	language: LangCode;
}

export interface GamePlayer extends ProfileData {
	/** Master player account ID */
	id: string;
	/** Title player account ID */
	entityId: string;
	/** The username used as the player's identifier */
	username: string;
	/** The display name for the player */
	name: string;
	type: PlayerType;
	role: PlayerRole;
}

/** All information about the authenticated user visible just to them in the profile page */
export interface AuthResponse {
	player: GamePlayer;
	email?: string;
	/** The list of connected providers the user has used to log in */
	providers?: ProviderId[];
	sessionTicket: string;
}

/** Partial profile update — only the provided fields change. */
export type ProfileUpdateRequest = Partial<ProfileData> & { displayName?: string };