import { GameId } from "./game_config";

export interface PushPreferences {
	gameInvite: boolean;
	yourTurn: boolean;
}

export interface PushDevice {
	endpoint: string;
	keys: { auth: string; p256dh: string };
}

export const DEFAULT_PUSH_PREFERENCES: PushPreferences = { gameInvite: true, yourTurn: true };

export type PushNotificationType = 'gameInvite' | 'yourTurn'
export type PushNotification =
    {
        type: 'gameInvite';
        playerId: string;
        roomId: string;
        gameId: GameId;
        inviterName: string;
	}
    | {
        type: 'yourTurn';
        playerId: string;
        roomId: string;
        gameId: GameId;
	};