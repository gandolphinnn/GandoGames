import { test, expect, Page } from '@playwright/test';
import { USERNAME_MAX_LENGTH, USERNAME_MIN_LENGTH } from '../../shared/dto/profile';

const MOCK_AUTH = {
	sessionTicket: 'e2e-session-ticket',
	player: { id: 'e2e-player', name: 'E2EGuest', icon: 'profile', theme: 'dark', notifications: { gameInvite: true, yourTurn: true }, language: 'en' },
};

async function mockApiDefaults(page: Page): Promise<void> {
	// GET auth/check returns just the player (the ticket travels in the Authorization header).
	await page.context().route('**/api/auth/check', route => route.fulfill({ json: MOCK_AUTH.player }));
	await page.context().route('**/api/auth/guestLogin', route => route.fulfill({ json: MOCK_AUTH }));
	await page.context().route('**/api/auth/login', route => route.fulfill({ json: MOCK_AUTH }));
	// GET rooms (the list endpoint).
	await page.context().route('**/api/rooms', route => route.fulfill({ json: [] }));
	await page.context().route('**/api/friends', route => route.fulfill({ json: { friends: [], incoming: [], outgoing: [] } }));
	// SignalR negotiate returns empty — prevents connection attempts in tests.
	await page.context().route('**/api/signalr/negotiate**', route =>
		route.fulfill({ json: { url: '', accessToken: '' } }),
	);
}

test.describe('Login page', () => {
	test.beforeEach(async ({ page }) => {
		await mockApiDefaults(page);
		// Clear any leftover session so the noAuthGuard lets us reach /login.
		await page.addInitScript(() => localStorage.clear());
	});

	test('renders login form with all expected elements', async ({ page }) => {
		await page.goto('/login');
		await expect(page.locator('h1')).toHaveText('Welcome back');
		await expect(page.locator('ion-input[formcontrolname="term"]')).toBeVisible();
		await expect(page.locator('ion-input[formcontrolname="password"]')).toBeVisible();
		await expect(page.getByRole('button', { name: /log in/i })).toBeVisible();
		await expect(page.getByRole('button', { name: /continue as guest/i })).toBeVisible();
	});

	test('shows signup link', async ({ page }) => {
		await page.goto('/login');
		await expect(page.getByRole('link', { name: /sign up/i })).toBeVisible();
	});

	test('switches the icon and validation as soon as the identifier contains @', async ({ page }) => {
		await page.goto('/login');
		const field = page.locator('ion-input[formcontrolname="term"]');
		const input = field.locator('input');
		const icon = field.locator('ion-icon[slot=start]');
		const error = page.locator('.field').filter({ has: field }).locator('.field-error');
		await expect(icon).toHaveAttribute('name', 'person-outline');

		await input.fill('alice@');
		await expect(icon).toHaveAttribute('name', 'mail-outline');
		await input.press('Tab');
		await expect(error).toHaveText('Enter a valid email');

		await input.fill('a'.repeat(USERNAME_MIN_LENGTH - 1));
		await expect(icon).toHaveAttribute('name', 'person-outline');
		await expect(error).toHaveText(`Username must be ${USERNAME_MIN_LENGTH}–${USERNAME_MAX_LENGTH} characters`);

		await input.fill('a'.repeat(USERNAME_MAX_LENGTH + 1));
		await expect(error).toHaveText(`Username must be ${USERNAME_MIN_LENGTH}–${USERNAME_MAX_LENGTH} characters`);

		await input.fill('alice');
		await expect(error).toHaveCount(0);
	});

	test('shows required error when the identifier is blank and blurred', async ({ page }) => {
		await page.goto('/login');
		const input = page.locator('ion-input[formcontrolname="term"]').locator('input');
		await input.click();
		await input.press('Tab');
		await expect(page.locator('.field-error').first()).toHaveText('Enter your username or email');
	});

	test('guest login succeeds and redirects to /games', async ({ page }) => {
		await page.goto('/login');
		await page.getByRole('button', { name: /continue as guest/i }).click();
		await expect(page).toHaveURL(/\/games/, { timeout: 10_000 });
	});

	for (const [kind, term] of [['username', 'alice'], ['email', 'alice@example.com']]) {
		test(`logs in using ${kind} and redirects to /games`, async ({ page }) => {
			await page.goto('/login');
			await page.locator('ion-input[formcontrolname="term"]').locator('input').fill(term);
			await page.locator('ion-input[formcontrolname="password"]').locator('input').fill('password123');
			const [request] = await Promise.all([
				page.waitForRequest(request => request.url().endsWith('/api/auth/login') && request.method() === 'POST'),
				page.getByRole('button', { name: /log in/i }).click(),
			]);
			expect(request.postDataJSON()).toEqual({ term, password: 'password123' });
			await expect(page).toHaveURL('/games');
		});
	}

	test('shows error toast when login API fails', async ({ page }) => {
		await page.context().route('**/api/auth/login', route =>
			route.fulfill({ status: 401, json: { error: 'Invalid credentials' } }),
		);
		await page.goto('/login');
		await page.locator('ion-input[formcontrolname="term"]').locator('input').fill('wrong@example.com');
		await page.locator('ion-input[formcontrolname="password"]').locator('input').fill('wrong');
		await page.getByRole('button', { name: /log in/i }).click();
		// Errors surface as a toast (BackendService toasts every failed call — see CLAUDE.md).
		await expect(page.locator('.toast-error .toast-message')).toHaveText('Invalid credentials', { timeout: 5_000 });
		await expect(page).toHaveURL(/\/login/); // failed login must not navigate away
	});
});

test.describe('Auth guard', () => {
	/* test('redirects unauthenticated users from / to /login', async ({ page }) => {
		await page.addInitScript(() => localStorage.clear());
		await page.goto('/');
		await expect(page).toHaveURL(/\/login/, { timeout: 5_000 });
	}); */

	test('redirects logged-in users away from /login to /games', async ({ page }) => {
		await mockApiDefaults(page);
		// Pre-seed the session ticket so UserService.init() restores the session.
		await page.addInitScript((ticket: string) => {
			localStorage.setItem('gg_session_ticket', ticket);
		}, MOCK_AUTH.sessionTicket);
		await page.goto('/login');
		await expect(page).toHaveURL(/\/games/, { timeout: 5_000 });
	});
});

test('profile subscribes, persists push preferences and unsubscribes this device', async ({ page }) => {
	const device = { endpoint: 'https://fcm.googleapis.com/fcm/send/test', keys: { auth: 'a'.repeat(22), p256dh: 'b'.repeat(87) } };
	// Simulate the browser provider without requesting real notification permission.
	await page.addInitScript(data => {
		const sub = {
			...data, toJSON: () => data,
			unsubscribe: async () => { sessionStorage.removeItem('test-sub'); return true; },
		};
		Object.defineProperties(PushManager.prototype, {
			getSubscription: { value: async () => sessionStorage.getItem('test-sub') ? sub : null },
			subscribe: { value: async () => { sessionStorage.setItem('test-sub', '1'); return sub; } },
		});
	}, device);
	const subscriptions: unknown[] = [];
	const removals: unknown[] = [];
	await page.context().route('**/api/notifications/subscribe', route => {
		subscriptions.push(route.request().postDataJSON());
		return route.fulfill({ status: 204 });
	});
	await page.context().route('**/api/notifications/unsubscribe', route => {
		removals.push(route.request().postDataJSON());
		return route.fulfill({ status: 204 });
	});
	await mockApiDefaults(page);
	await page.addInitScript(ticket => localStorage.setItem('gg_session_ticket', ticket), MOCK_AUTH.sessionTicket);
	let preferences = { gameInvite: true, yourTurn: true };
	await page.context().route('**/api/auth/check', route =>
		route.fulfill({ json: { ...MOCK_AUTH.player, notifications: preferences } }));
	await page.context().route('**/api/profile', route => {
		const body = route.request().postDataJSON();
		expect(route.request().method()).toBe('PATCH');
		expect(Object.keys(body)).toEqual(['notifications']);
		preferences = body.notifications;
		return route.fulfill({ json: { ...MOCK_AUTH.player, notifications: preferences } });
	});
	await page.goto('/profile');
	const enable = page.locator('ion-toggle').filter({ hasText: 'Enable on this device' });
	const toggle = page.locator('ion-toggle').filter({ hasText: 'Your turn' });
	await expect(toggle).toHaveCount(0);
	await enable.click();
	await expect.poll(() => subscriptions).toEqual([device]);
	await toggle.click();
	expect(preferences.yourTurn).toBe(true);
	await page.locator('.save-button').click();
	await expect.poll(() => preferences).toEqual({ gameInvite: true, yourTurn: false });
	await page.reload();
	await expect(toggle).toHaveAttribute('aria-checked', 'false');
	await expect(page.locator('ion-toggle').filter({ hasText: 'Game invitations' })).toHaveAttribute('aria-checked', 'true');
	await enable.click();
	await expect.poll(() => removals).toEqual([{ endpoint: device.endpoint }]);
	await expect(toggle).toHaveCount(0);
	expect(await page.evaluate(() => sessionStorage.getItem('test-sub'))).toBeNull();
});
