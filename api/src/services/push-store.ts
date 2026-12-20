import { PlayFabServer } from 'playfab-sdk';
import { DEFAULT_PUSH_PREFERENCES, ErrorCode, PushDevice, PushPreferences } from '@gandogames/shared/dto';
import { pfPromise } from '..';
import { withRoomLock } from './lock';

interface PushData {
	preferences: PushPreferences;
	subscriptions: PushDevice[];
}

export async function readPush(playerId: string): Promise<PushData> {
	const result = await pfPromise<PlayFabServerModels.GetUserDataResult>(cb =>
		PlayFabServer.GetUserInternalData({ PlayFabId: playerId, Keys: ['notifications'] }, cb)
	);
	const raw = result.Data?.notifications?.Value;
	const stored: Partial<PushData> = raw ? JSON.parse(raw) : {};
	return {
		preferences: {
			gameInvite: stored.preferences?.gameInvite ?? DEFAULT_PUSH_PREFERENCES.gameInvite,
			yourTurn: stored.preferences?.yourTurn ?? DEFAULT_PUSH_PREFERENCES.yourTurn,
		},
		subscriptions: stored.subscriptions ?? [],
	};
}

export function changePush(playerId: string, change: (data: PushData) => void): Promise<void> {
	return withRoomLock('push/' + playerId, async () => {
		const data = await readPush(playerId);
		const before = JSON.stringify(data);
		change(data);
		const notifications = JSON.stringify(data);
		if (before === notifications) return;
		await pfPromise<PlayFabServerModels.UpdateUserDataResult>(cb =>
			PlayFabServer.UpdateUserInternalData({ PlayFabId: playerId, Data: { notifications } }, cb));
	});
}

// Only send outbound requests to HTTPS push providers, never arbitrary client URLs.
export function validDevice(device: PushDevice): boolean {
	if (typeof device?.endpoint !== 'string' || device.endpoint.length > 2048 ||
		typeof device.keys?.auth !== 'string' || !/^[A-Za-z0-9_-]{22}$/.test(device.keys.auth) ||
		typeof device.keys?.p256dh !== 'string' || !/^[A-Za-z0-9_-]{87}$/.test(device.keys.p256dh)) return false;
	try {
		const url = new URL(device.endpoint);
		return url.protocol === 'https:' && !url.port && !url.username && !url.password && !url.hash &&
			['fcm.googleapis.com', 'updates.push.services.mozilla.com', 'web.push.apple.com',
			 'notify.windows.com', 'push.services.mozilla.com', 'push.apple.com']
				.some(host => url.hostname === host || url.hostname.endsWith('.' + host));
	} catch { return false; }
}

export function subscribe(playerId: string, device: PushDevice) {
	return changePush(playerId, data => {
		const { endpoint, keys: { auth, p256dh } } = device;
		const index = data.subscriptions.findIndex(s => s.endpoint === endpoint);
		if (index < 0 && data.subscriptions.length >= 10) throw new Error(ErrorCode.InvalidData);
		data.subscriptions[index < 0 ? data.subscriptions.length : index] = { endpoint, keys: { auth, p256dh } };
	});
}
