import { PlayFab } from 'playfab-sdk';
import { PlayerObjectsCtx } from './playerObjects';

jest.mock('playfab-sdk', () => ({
	PlayFab: { settings: { titleId: 'test', developerSecretKey: 'test-key' },
		GetServerUrl: () => 'https://test.playfabapi.com', MakeRequest: jest.fn() },
}));

it('uses SDK credentials per request, renews a rejected token and reuses it for writes', async () => {
	const transport = (PlayFab as typeof PlayFab & { MakeRequest: jest.Mock }).MakeRequest;
	const host = 'https://test.playfabapi.com/';
	const token = (value: string) => ({ data: { EntityToken: value, TokenExpiration: new Date(Date.now() + 3600000).toISOString() } });
	const Entity = { Id: 'player', Type: 'title_player_account' };
	transport
		.mockImplementationOnce((_url, _body, _header, _key, cb) => cb(null, token('first')))
		.mockImplementationOnce((_url, _body, _header, _key, cb) => cb({ error: 'EntityTokenInvalid' }, null))
		.mockImplementationOnce((_url, _body, _header, _key, cb) => cb(null, token('second')))
		.mockImplementationOnce((_url, _body, _header, _key, cb) => cb(null, { data: { Objects: {} } }))
		.mockImplementationOnce((_url, _body, _header, _key, cb) => cb(null, { data: {} }));
	await expect(PlayerObjectsCtx.get({ Entity })).resolves.toEqual({ Objects: {} });
	await PlayerObjectsCtx.set({ Entity, Objects: [] });
	const auth = [host + 'Authentication/GetEntityToken', {}, 'X-SecretKey', 'test-key'];
	expect(transport.mock.calls.map(args => args.slice(0, 4))).toEqual([
		auth,
		[host + 'Object/GetObjects', { Entity }, 'X-EntityToken', 'first'],
		auth,
		[host + 'Object/GetObjects', { Entity }, 'X-EntityToken', 'second'],
		[host + 'Object/SetObjects', { Entity, Objects: [] }, 'X-EntityToken', 'second'],
	]);
});
