import { StorageService } from '../storage.service';

describe('StorageService', () => {
	afterEach(() => localStorage.removeItem('gg_auth_language'));

	it('preserves existing language preferences and orders consecutive writes', async () => {
		const key = 'authLanguage';
		localStorage.setItem('gg_auth_language', 'old');
		const storage = new StorageService();
		expect(await storage.getString(key)).toBe('old');
		await Promise.all([storage.setString(key, 'first'), storage.setString(key, 'last')]);
		expect(await new StorageService().getString(key)).toBe('last');
	});

	it('keeps the active session in memory if browser storage is blocked', async () => {
		spyOn(Storage.prototype, 'setItem').and.throwError('Storage blocked');
		const storage = new StorageService();
		await storage.setString('sessionTicket', 'test-ticket');
		expect(storage.sessionTicket).toBe('test-ticket');
		expect(await storage.getString('sessionTicket')).toBe('test-ticket');
	});
});
