/* import { randomUUID } from 'node:crypto';
import { GameState, RoomData } from '@gandogames/shared/dto';
import { QueueClient } from '@azure/storage-queue';

export const queueName = 'push-notifications';
export type PushEvent = { roomId: string; playerId: string; expires: number } & (
	| { type: 'yourTurn'; turnId: string }
	| { type: 'gameInvite'; hostId: string }
);

export function publicKey() {
	const env = process.env;
	return env.AzureWebJobsStorage && env.VAPID_SUBJECT && env.VAPID_PRIVATE_KEY && env.VAPID_PUBLIC_KEY || null;
}

let queue: Promise<QueueClient> | undefined;
async function openQueue() {
	const client = new QueueClient(process.env.AzureWebJobsStorage!, queueName, { retryOptions: { maxTries: 2, tryTimeoutInMs: 2000 } });
	await client.createIfNotExists();
	return client;
}

export async function enqueue(event?: PushEvent) {
	if (!event || !publicKey()) return;
	try {
		const client = await (queue ??= openQueue().catch(e => { queue = undefined; throw e; }));
		const message = Buffer.from(JSON.stringify(event)).toString('base64');
		await client.sendMessage(message, { visibilityTimeout: event.type === 'yourTurn' ? 5 : 0, messageTimeToLive: 300 });
	} catch {
		// The move is already persisted. Do not make the client replay it.
		console.error('Push enqueue failed', event.type);
	}
}

type TurnState = GameState & { gamePhase?: string; pushTurnId?: string };
export function activePlayer(state: TurnState) {
	if (state.phase !== 'playing' || ['result', 'showdown', 'game-over'].includes(state.gamePhase ?? '')) return;
	const player = state.players[state.currentPlayerIndex];
	return player?.type === 'bot' ? undefined : player?.id;
}

export function changeTurn(room: RoomData, state: TurnState, previous?: string): PushEvent | undefined {
	const playerId = activePlayer(state);
	if (previous === playerId) return;
	delete state.pushTurnId;
	if (!playerId) return;
	state.pushTurnId = randomUUID();
	return { type: 'yourTurn', playerId, roomId: room.id, turnId: state.pushTurnId, expires: Date.now() + 120000 };
}

export function currentTurn(state: TurnState, playerId: string, turnId: string) {
	return activePlayer(state) === playerId && state.pushTurnId === turnId;
}
 */