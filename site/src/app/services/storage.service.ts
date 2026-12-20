import { Service } from '@angular/core';
import { Capacitor } from '@capacitor/core';
import { Preferences } from '@capacitor/preferences';

export type StorageKey = 'sessionTicket' | 'guestId' | 'authLanguage' | 'pushOwner';

function storageKey(key: StorageKey): string {
	if (key === 'sessionTicket') return 'gg_session_ticket';
	if (key === 'guestId') return 'gg_guest_id';
	if (key === 'pushOwner') return 'gg_push_owner';
	return 'gg_auth_language';
}

@Service()
export class StorageService {
	// NativeStorage preserves the original unprefixed keys in the browser.
	private readonly ready = Capacitor.isNativePlatform()
		? Promise.resolve()
		: Preferences.configure({ group: 'NativeStorage' });
	private readonly memory = new Map<StorageKey, string | null>();
	private pending = Promise.resolve();

	public get sessionTicket(): string | null {
		return this.memory.get('sessionTicket') ?? null;
	}

	public async getString(key: StorageKey): Promise<string | null> {
		if (!this.memory.has(key)) {
			let value: string | null;
			try {
				await this.ready;
				value = (await Preferences.get({ key: storageKey(key) })).value;
			} catch {
				return this.memory.get(key) ?? null;
			}
			if (!this.memory.has(key)) this.memory.set(key, value);
		}
		return this.memory.get(key) ?? null;
	}

	public setString(key: StorageKey, value: string | null): Promise<void> {
		this.memory.set(key, value);
		// Keep rapid edits and logout ordered even across asynchronous native calls.
		this.pending = this.pending.then(async () => {
			await this.ready;
			const name = storageKey(key);
			if (value === null) await Preferences.remove({ key: name });
			else await Preferences.set({ key: name, value });
		}).catch(() => {
			console.warn('Preferences unavailable. Changes are held in memory only.');
		});
		return this.pending;
	}

	public remove(key: StorageKey): Promise<void> {
		return this.setString(key, null);
	}
}
