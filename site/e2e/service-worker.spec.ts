import { expect, test } from '@playwright/test';

test('the service worker responds on first visit and reload', async ({ page }) => {
	const logs: string[] = [];
	page.on('console', message => logs.push(message.text()));
	const ready = '[GandoGames] Service Worker attivo e funzionante.';
	await page.goto('/login');
	await expect.poll(() => logs, { timeout: 15000 }).toContain(ready);
	expect(await page.evaluate(() => navigator.serviceWorker.controller?.scriptURL)).toMatch(/\/service-worker\.js$/);
	const manifest = await page.request.get('/ngsw.json');
	expect((await manifest.json()).index).toBe('/index.html');
	logs.length = 0;
	await page.reload();
	await expect.poll(() => logs).toContain(ready);
});
