import { test, expect, Page } from '@playwright/test';
import type { AuthResponse, RoomData } from '../../shared/dto';

const MOCK_AUTH: AuthResponse = {
	sessionTicket: 'e2e-session-ticket',
	player: {
		id: 'e2e-player', entityId: 'e2e-entity', name: 'E2EPlayer',
		icon: 'profile', theme: 'dark', notifications: { gameInvite: true, yourTurn: true }, language: 'en', type: 'guest', role: '',
	},
};

const MOCK_ROOM: RoomData = {
	id: 'ROOM01',
	hostId: 'e2e-player',
	gameId: 'pankov',
	access: 'public',
	players: [MOCK_AUTH.player],
	kickedPlayers: [],
	phase: 'waiting',
	chat: [],
	lastUpdate: new Date(),
};

async function loginAs(page: Page, rooms: RoomData[] = []): Promise<void> {
	// Seed the session ticket so UserService.init() restores the session via auth/check.
	await page.addInitScript((ticket: string) => {
		localStorage.setItem('gg_session_ticket', ticket);
	}, MOCK_AUTH.sessionTicket);

	// GET auth/check returns just the player (the ticket travels in the Authorization header).
	await page.context().route('**/api/auth/check', route => route.fulfill({ json: MOCK_AUTH.player }));
	// GET rooms (the list endpoint).
	await page.context().route('**/api/rooms', route => route.fulfill({ json: rooms }));
	await page.context().route('**/api/friends', route => route.fulfill({ json: { friends: [], incoming: [], outgoing: [] } }));
	await page.context().route('**/api/signalr/negotiate**', route =>
		route.fulfill({ json: { url: '', accessToken: '' } }),
	);
}

test.describe('Room list (/rooms/list)', () => {
	test('loads and displays the rooms list page after login', async ({ page }) => {
		await loginAs(page);
		await page.goto('/rooms/list');
		await expect(page).toHaveURL('/rooms/list');
		await expect(page.locator('gg-room-list')).toBeVisible();
	});

	test('loads public rooms with GET /rooms and displays them', async ({ page }) => {
		const host = { ...MOCK_AUTH.player, id: 'other-player', entityId: 'other-entity', name: 'Other host' };
		await loginAs(page, [{ ...MOCK_ROOM, hostId: host.id, players: [host] }]);

		const response = page.waitForResponse(response =>
			new URL(response.url()).pathname === '/api/rooms' && response.request().method() === 'GET',
		);
		await page.goto('/rooms/list');
		expect((await response).ok()).toBe(true);
		await expect(page.locator('gg-room-list .room-card').filter({ hasText: 'Other host' })).toBeVisible();
	});

	test('shows the empty state when there are no open rooms', async ({ page }) => {
		await loginAs(page);
		await page.goto('/rooms/list');
		const list = page.locator('gg-room-list');
		await expect(list.getByText('No open rooms to join')).toBeVisible();
		await expect(list.locator('.room-card')).toHaveCount(0);
	});
});

test.describe('Room creation', () => {
	test('creates the selected game and opens its lobby', async ({ page }) => {
		await loginAs(page);
		await page.context().route('**/api/rooms', route => {
			if (route.request().method() === 'POST') return route.fulfill({ json: MOCK_ROOM });
			return route.fallback();
		});
		await page.context().route('**/api/rooms/' + MOCK_ROOM.id, route => route.fulfill({ json: MOCK_ROOM }));
		await page.context().route('**/api/rooms/*/game/state', route => route.fulfill({ json: null }));

		await page.goto('/rooms/list');
		await page.getByRole('button', { name: /new room/i }).click();
		await expect(page).toHaveURL('/rooms/new');
		await page.getByRole('button', { name: /^Pankov/ }).click();

		const [request] = await Promise.all([
			page.waitForRequest(request => new URL(request.url()).pathname === '/api/rooms' && request.method() === 'POST'),
			page.getByRole('button', { name: 'Create Room', exact: true }).click(),
		]);
		expect(request.postDataJSON()).toEqual({ game: 'pankov' });
		await expect(page).toHaveURL('/room/' + MOCK_ROOM.id);
	});
});

// Commented because it should be rewritten
// test.describe('Two-player lobby (multiplayer context)', () => {
// 	test('two browser contexts can navigate to the same room', async ({ browser }) => {
// 		const ctx1 = await browser.newContext();
// 		const ctx2 = await browser.newContext();
// 		const page1 = await ctx1.newPage();
// 		const page2 = await ctx2.newPage();

// 		const auth1 = { ...MOCK_AUTH, player: { id: 'p1', name: 'Alice', icon: 'profile', theme: 'dark', language: 'en' } };
// 		const auth2 = { ...MOCK_AUTH, sessionTicket: 'ticket-2', player: { id: 'p2', name: 'Bob', icon: 'profile', theme: 'dark', language: 'en' } };
// 		const room = { ...MOCK_ROOM, players: [auth1.player, auth2.player] };

// 		for (const [p, auth] of [[page1, auth1], [page2, auth2]] as const) {
// 			await p.addInitScript((ticket: string) => localStorage.setItem('gg_session_ticket', ticket), auth.sessionTicket);
// 			await p.route('**/api/auth/check', r => r.fulfill({ json: auth.player }));
// 			await p.route('**/api/rooms', r => r.fulfill({ json: [room] }));
// 			await p.route(`**/api/rooms/${room.id}`, r => r.fulfill({ json: room }));
// 			await p.route('**/api/signalr/negotiate**', r => r.fulfill({ json: { url: '', accessToken: '' } }));
// 			await p.route('**/api/rooms/*/game/state', r => r.fulfill({ json: null }));
// 		}

// 		await page1.goto('/room');
// 		await page2.goto('/room');

// 		await expect(page1).toHaveURL(/\/room/, { timeout: 10_000 });
// 		await expect(page2).toHaveURL(/\/room/, { timeout: 10_000 });

// 		await ctx1.close();
// 		await ctx2.close();
// 	});
// });
