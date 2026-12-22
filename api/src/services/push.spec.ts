/* import { GameState, RoomData } from '@gandogames/shared/dto';
import { PlayFabServer } from 'playfab-sdk';
import { sendNotification } from 'web-push';
import { PlayfabCtx } from '..';
import { changeTurn, currentTurn, enqueue, PushEvent } from './push-events';
import { changePush, readPush, subscribe, validDevice } from './push-store';
import { deliver } from './push-delivery';

jest.mock('web-push', () => ({ sendNotification: jest.fn() }));
jest.mock('playfab-sdk', () => ({ PlayFabServer: {
	GetUserInternalData: jest.fn(), UpdateUserInternalData: jest.fn(), GetUserData: jest.fn(), GetFriendsList: jest.fn(),
} }));
jest.mock('..', () => ({
	PlayfabCtx: { rooms: { get: jest.fn() }, roomGame: jest.fn() },
	pfPromise: (run: Function) => new Promise(resolve => run(resolve)),
}));
const mockSend = jest.fn();
jest.mock('@azure/storage-queue', () => ({
	QueueClient: jest.fn(() => ({ createIfNotExists: jest.fn(), sendMessage: mockSend })),
}));
const device = { endpoint: 'https://fcm.googleapis.com/fcm/send/test', keys: { auth: 'a'.repeat(22), p256dh: 'b'.repeat(87) } };
const room = { id: 'ROOM01', hostId: 'host', gameId: 'poker', players: [{ id: 'host', name: 'Alex' }],
	phase: 'waiting', access: 'public' } as RoomData;
const invite: PushEvent = { type: 'gameInvite', hostId: 'host', roomId: room.id, playerId: 'A', expires: Date.now() + 60000 };
let raw: string | undefined;
beforeEach(() => {
	jest.clearAllMocks();
	raw = undefined;
	Object.assign(process.env, { AzureWebJobsStorage: 'fake', VAPID_PRIVATE_KEY: 'private', VAPID_PUBLIC_KEY: 'public', VAPID_SUBJECT: 'mailto:test@example.org' });
	(PlayFabServer.GetUserInternalData as jest.Mock).mockImplementation((_, cb) => cb({ Data: { notifications: { Value: raw } } }));
	(PlayFabServer.UpdateUserInternalData as jest.Mock).mockImplementation((req, cb) => { raw = req.Data.notifications; cb({}); });
	(PlayFabServer.GetUserData as jest.Mock).mockImplementation((_, cb) => cb({ Data: { language: { Value: 'it' } } }));
	(PlayFabServer.GetFriendsList as jest.Mock).mockImplementation((_, cb) => cb({ Friends: [{ FriendPlayFabId: 'host', Tags: ['accepted'] }] }));
	(PlayfabCtx.rooms.get as jest.Mock).mockResolvedValue(room);
});

it('serializes device and preference updates inside a single private object', async () => {
	await Promise.all([subscribe('A', device), subscribe('A', device),
		changePush('A', data => { data.preferences.yourTurn = false; })]);
	expect(await readPush('A')).toEqual({ preferences: { gameInvite: true, yourTurn: false }, subscriptions: [device] });
	expect(validDevice({ ...device, endpoint: 'https://localhost/a' })).toBe(false);
});

it('delays turns, discards old turns even when the player returns and ignores bots', async () => {
	const state = { phase: 'playing', players: [{ id: 'A' }, { id: 'B', type: 'bot' }], currentPlayerIndex: 0 } as GameState;
	const event = changeTurn(room, state)!;
	await enqueue(event);
	expect(mockSend).toHaveBeenCalledWith(expect.any(String), expect.objectContaining({ visibilityTimeout: 5 }));
	expect(changeTurn(room, state, 'A')).toBeUndefined();
	state.currentPlayerIndex = 1;
	expect(changeTurn(room, state, 'A')).toBeUndefined();
	state.currentPlayerIndex = 0;
	changeTurn(room, state);
	expect(event.type === 'yourTurn' && currentTurn(state, 'A', event.turnId)).toBe(false);
	await subscribe('A', device);
	(PlayfabCtx.rooms.get as jest.Mock).mockResolvedValue({ ...room, phase: 'playing', players: state.players });
	(PlayfabCtx.roomGame as jest.Mock).mockReturnValue({ get: async () => state });
	await deliver(event);
	expect(sendNotification).not.toHaveBeenCalled();
	await deliver(changeTurn(room, state)!);
	expect(sendNotification).toHaveBeenCalledTimes(1);
});

it('skips disabled, expired and closed invites', async () => {
	await subscribe('A', device);
	await deliver({ ...invite, expires: 0 });
	(PlayfabCtx.rooms.get as jest.Mock).mockResolvedValueOnce({ ...room, access: 'closed' });
	await deliver(invite);
	await changePush('A', data => { data.preferences.gameInvite = false; });
	await deliver(invite);
	expect(sendNotification).not.toHaveBeenCalled();
});

it('sends a localized room link and removes only gone endpoints', async () => {
	await subscribe('A', device);
	const other = { ...device, endpoint: device.endpoint + '2' };
	await subscribe('A', other);
	(sendNotification as jest.Mock).mockRejectedValueOnce({ statusCode: 410 });
	await deliver(invite);
	const { notification } = JSON.parse((sendNotification as jest.Mock).mock.calls[0][1]);
	expect(notification.title).toBe('Invito a giocare');
	expect(notification.data.onActionClick.default.url).toBe('/room/ROOM01');
	expect((await readPush('A')).subscriptions).toEqual([other]);
});
 */
import { API } from '@gandogames/shared/dto';
import { PlayFabServer } from 'playfab-sdk';
import { registerEndpoint } from '..';
import '../functions/http/profile';
import '../functions/http/notifications';
import { Push } from './push';

jest.mock('playfab-sdk', () => ({ PlayFabServer: {
	GetUserInternalData: jest.fn(), UpdateUserInternalData: jest.fn(),
} }));
jest.mock('..', () => ({
	registerEndpoint: jest.fn(),
	pfPromise: (run: Function) => new Promise(resolve => run(resolve)),
}));

it('updates profile preferences while keeping subscriptions private and intact', async () => {
	let raw: string | undefined;
	(PlayFabServer.GetUserInternalData as jest.Mock).mockImplementation((_, cb) => cb({ Data: { notifications: { Value: raw } } }));
	(PlayFabServer.UpdateUserInternalData as jest.Mock).mockImplementation((req, cb) => { raw = req.Data.notifications; cb({}); });
	const handler = (endpoint: unknown) => (registerEndpoint as jest.Mock).mock.calls.find(([e]) => e === endpoint)![1];
	const player = { id: 'alice', name: 'Alice', notifications: (await Push.readPush('alice')).preferences };
	expect(player.notifications).toEqual({ gameInvite: true, yourTurn: true });
	const device = { endpoint: 'https://fcm.googleapis.com/fcm/send/test', keys: { auth: 'a'.repeat(22), p256dh: 'b'.repeat(87) } };
	await handler(API.notifications.subscribe)(device, {}, {}, player);
	await handler(API.notifications.subscribe)(device, {}, {}, player);
	expect(PlayFabServer.UpdateUserInternalData).toHaveBeenCalledTimes(1);
	const notifications = { gameInvite: false, yourTurn: true };
	const result = await handler(API.profile.update)({ notifications: { ...notifications, subscriptions: [] } }, {}, {}, player);
	expect(result.notifications).toEqual(notifications);
	expect(result).not.toHaveProperty('subscriptions');
	expect(await Push.readPush(player.id)).toEqual({ preferences: notifications, subscriptions: [device] });
	await expect(handler(API.profile.update)({ notifications: { yourTurn: 'bad' } }, {}, {}, player)).rejects.toThrow();
	await handler(API.notifications.unsubscribe)({ endpoint: device.endpoint }, {}, {}, player);
	expect(await Push.readPush(player.id)).toEqual({ preferences: notifications, subscriptions: [] });
});

it('scopes concurrent devices to the authenticated player and refreshes keys by endpoint', async () => {
	const stored = new Map<string, string>();
	(PlayFabServer.GetUserInternalData as jest.Mock).mockImplementation((req, cb) =>
		cb({ Data: { notifications: { Value: stored.get(req.PlayFabId) } } }));
	(PlayFabServer.UpdateUserInternalData as jest.Mock).mockImplementation((req, cb) => {
		stored.set(req.PlayFabId, req.Data.notifications);
		cb({});
	});
	const run = (endpoint: unknown, body: unknown, id = 'alice', notifier = {}) =>
		(registerEndpoint as jest.Mock).mock.calls.find(([e]) => e === endpoint)![1](body, {}, notifier, { id });
	const { subscribe, unsubscribe } = API.notifications;
	const phone = { endpoint: 'https://fcm.googleapis.com/fcm/send/phone', keys: { auth: 'a'.repeat(22), p256dh: 'b'.repeat(87) } };
	const pc = { ...phone, endpoint: 'https://updates.push.services.mozilla.com/wpush/v2/pc' };
	await Promise.all([run(subscribe, phone), run(subscribe, pc)]);
	const refreshed = { ...phone, keys: { ...phone.keys, auth: 'c'.repeat(22) } };
	await run(subscribe, { ...refreshed, playerId: 'bob' });
	await run(unsubscribe, { endpoint: phone.endpoint, playerId: 'alice' }, 'bob');
	expect((await Push.readPush('alice')).subscriptions).toEqual(expect.arrayContaining([refreshed, pc]));
	expect((await Push.readPush('bob')).subscriptions).toEqual([]);
	await run(unsubscribe, phone);
	await run(unsubscribe, phone);
	expect((await Push.readPush('alice')).subscriptions).toEqual([pc]);
	for (const body of [undefined, {}, { ...phone, endpoint: 'https://localhost/test' }, { ...phone, keys: {} }]) {
		const notifier = {};
		await expect(run(subscribe, body, 'alice', notifier)).rejects.toThrow();
		expect(notifier).toEqual({ errorCode: 400 });
	}
	await expect(run(unsubscribe, {}, 'alice')).rejects.toThrow();
	expect((await Push.readPush('alice')).subscriptions).toEqual([pc]);
});
