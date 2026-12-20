import { inject, Service, signal } from '@angular/core';
import { SwPush } from '@angular/service-worker';
import { firstValueFrom, timeout } from 'rxjs';
import { API, VAPID_PUBLIC_KEY } from '@gandogames/shared/dto';
import { BackendService, StorageService } from '@gandogames/services';

@Service()
export class PushService {
	private readonly sw = inject(SwPush, { optional: true });
	private readonly backend = inject(BackendService);
	private readonly storage = inject(StorageService);
	private owner = '';
	private pending: Promise<void> = Promise.resolve();
	readonly available = !!this.sw?.isEnabled && 'PushManager' in window && 'Notification' in window;
	readonly publicKey = VAPID_PUBLIC_KEY;
	readonly enabled = signal(false);
	readonly busy = signal(false);
	readonly error = signal(false);

	constructor() {
		this.sw?.pushSubscriptionChanges.subscribe(({ oldSubscription, newSubscription }) => {
			if (!this.owner || !this.enabled()) return;
			this.run(async () => {
				if (newSubscription) await this.register(newSubscription);
				if (oldSubscription && oldSubscription.endpoint !== newSubscription?.endpoint)
					await this.remove(oldSubscription.endpoint);
				this.enabled.set(!!newSubscription);
			});
		});
	}

	private run(action: () => Promise<void>) {
		if (this.busy()) return;
		this.busy.set(true);
		this.error.set(false);
		this.pending = action().catch(() => this.error.set(true)).finally(() => this.busy.set(false));
		return this.pending;
	}

	private subscription() {
		return firstValueFrom(this.sw!.subscription.pipe(timeout(5000)));
	}

	private async register(subscription: PushSubscription) {
		const keys = subscription.toJSON().keys;
		if (!keys?.['auth'] || !keys['p256dh']) throw new Error('Missing subscription keys');
		await this.backend.call(API.notifications.subscribe, { body: {
			endpoint: subscription.endpoint, keys: { auth: keys['auth'], p256dh: keys['p256dh'] },
		} });
	}

	private remove(endpoint: string) {
		return this.backend.call(API.notifications.unsubscribe, { body: { endpoint } });
	}

	// Restore existing consent only. Permission prompts belong to the button click.
	start(playerId: string) {
		this.owner = playerId;
		if (!this.available) return;
		return this.run(async () => {
			const stored = await this.storage.getString('pushOwner');
			const sub = await this.subscription();
			if (!sub || this.owner !== playerId) return;
			if (stored !== playerId) {
				await sub.unsubscribe();
				return;
			}
			this.enabled.set(true);
			await this.register(sub);
		});
	}

	toggleDevice() {
		const serverPublicKey = this.publicKey;
		if (!this.available || !this.owner) return;
		return this.run(async () => {
			if (this.enabled()) return this.detach();
			if (!serverPublicKey) return;
			const sub = await this.sw!.requestSubscription({ serverPublicKey });
			try {
				await this.register(sub);
				await this.storage.setString('pushOwner', this.owner);
				this.enabled.set(true);
			} catch (error) {
				await sub.unsubscribe();
				throw error;
			}
		});
	}

	private async detach() {
		const sub = await this.subscription();
		if (sub) {
			await this.remove(sub.endpoint);
			await sub.unsubscribe();
		}
		this.enabled.set(false);
		await this.storage.remove('pushOwner');
	}

	async stop() {
		await this.pending;
		if (this.enabled()) {
			try { await this.detach(); }
			catch {
				// Revoke locally even when the API cannot be reached.
				await this.storage.remove('pushOwner');
				await this.sw?.unsubscribe().catch(() => undefined);
			}
		}
		this.owner = '';
		this.enabled.set(false);
	}
}
