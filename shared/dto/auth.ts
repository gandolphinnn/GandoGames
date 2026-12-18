import { Player, ProviderId, PlayerType, PlayerData } from "./profile";

export const PASSWORD_MIN_LENGTH = 6;
export const PASSWORD_MAX_LENGTH = 100;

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

/** Contains all public information about a game player */
export interface GamePlayer extends PlayerData {
	/** Master player account ID */
	id: string;
	/** Title player account ID */
	entityId: string;
	type: PlayerType;
}

/** All information about the authenticated user visible just to them in the profile page */
export interface AuthResponse {
	player: Player;
	sessionTicket: string;
}