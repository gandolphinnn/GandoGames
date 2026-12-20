/* import { PlayFabServer } from 'playfab-sdk';
import { sendNotification } from 'web-push';
import { ErrorCode, GAMES_CONFIG, RoomData } from '@gandogames/shared/dto';
import { pfPromise } from '..';
import { PlayfabCtx } from './playfabCtx';
import { currentTurn, publicKey, PushEvent } from './push-events';
import { changePush, readPush, validDevice } from './push-store';

async function resolveRoom(event: PushEvent): Promise<RoomData | undefined> {
	const { roomId, playerId } = event;
	const room = await PlayfabCtx.rooms.get(roomId);
	if (!room || room.kickedPlayers?.includes(playerId)) return;
	const member = room.players.some(p => p.id === playerId);
	if (event.type === 'yourTurn') {
		if (!member || room.phase !== 'playing') return;
		const state = await PlayfabCtx.roomGame(room.gameId).get(roomId);
		if (state && currentTurn(state, playerId, event.turnId)) return room;
		return;
	}
	if (member || room.phase !== 'waiting' || room.access === 'closed' || room.hostId !== event.hostId ||
		room.players.length >= GAMES_CONFIG[room.gameId].maxPlayers) return;
	const result = await pfPromise<PlayFabServerModels.GetFriendsListResult>(cb =>
		PlayFabServer.GetFriendsList({ PlayFabId: playerId }, cb));
	if (result.Friends?.some(f => f.FriendPlayFabId === event.hostId && f.Tags?.[0] === 'accepted')) return room;
}

export async function deliver(event: PushEvent) {
	const key = publicKey();
	if (!key || event.expires <= Date.now()) return;
	const data = await readPush(event.playerId);
	if (!data.preferences[event.type] || !data.subscriptions.length) return;
	const room = await resolveRoom(event).catch(error => {
		if (error?.message === ErrorCode.RoomNotFound || error?.message === ErrorCode.GameNotFound) return;
		throw error;
	});
	if (!room) return;
	const profile = await pfPromise<PlayFabServerModels.GetUserDataResult>(cb =>
		PlayFabServer.GetUserData({ PlayFabId: event.playerId, Keys: ['language'] }, cb));
	const it = profile.Data?.language?.Value === 'it';
	const invite = event.type === 'gameInvite';
	const host = room.players.find(p => p.id === room.hostId)?.name ?? 'GandoGames';
	const game = room.gameId[0].toUpperCase() + room.gameId.slice(1);
	const url = '/room/' + encodeURIComponent(room.id);
	const payload = JSON.stringify({ notification: {
		title: invite ? (it ? 'Invito a giocare' : 'Game invitation') : (it ? 'È il tuo turno!' : 'Your turn!'),
		body: invite ? host + (it ? ' ti invita a giocare a ' : ' invited you to play ') + game : game,
		tag: 'room-' + room.id,
		data: { onActionClick: { default: { operation: 'navigateLastFocusedOrOpen', url } } },
	} });
	const TTL = Math.floor((event.expires - Date.now()) / 1000);
	if (TTL <= 0) return;
	const expired = new Set<string>();
	let retry = false;
	await Promise.all(data.subscriptions.filter(validDevice).map(async device => {
		try {
			await sendNotification(device, payload, { TTL, timeout: 8000, vapidDetails: {
				publicKey: key, privateKey: process.env.VAPID_PRIVATE_KEY!, subject: process.env.VAPID_SUBJECT!,
			} });
		} catch (error) {
			const status = (error as { statusCode?: number }).statusCode;
			if (status === 404 || status === 410) expired.add(device.endpoint);
			else if (!status || status === 429 || status >= 500) retry = true;
			else console.warn('Push rejected', status);
		}
	}));
	if (expired.size) await changePush(event.playerId, latest => {
		latest.subscriptions = latest.subscriptions.filter(s => !expired.has(s.endpoint));
	});
	if (retry) throw new Error('Temporary push delivery failure');
}
 */