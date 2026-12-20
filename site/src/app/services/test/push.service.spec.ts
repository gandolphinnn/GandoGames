import { TestBed } from '@angular/core/testing';
import { SwPush } from '@angular/service-worker';
import { NEVER, of } from 'rxjs';
import { API } from '@gandogames/shared/dto';
import { PushService } from '../push.service';
import { BackendService } from '../backend.service';
import { StorageService } from '../storage.service';

describe('PushService', () => {
	it('asks only on explicit opt-in, keeps account settings separate and revokes on logout', async () => {
		const sub = { endpoint: 'https://example.test/push', toJSON: () => ({ keys: { auth: 'a', p256dh: 'b' } }),
			unsubscribe: jasmine.createSpy().and.resolveTo(true) };
		const sw = { isEnabled: true, pushSubscriptionChanges: NEVER, subscription: of(null as typeof sub | null),
			requestSubscription: jasmine.createSpy().and.resolveTo(sub) };
		const call = jasmine.createSpy().and.resolveTo(undefined);
		const storage = { getString: async () => null, setString: jasmine.createSpy(), remove: jasmine.createSpy() };
		TestBed.configureTestingModule({ providers: [PushService, { provide: SwPush, useValue: sw },
			{ provide: BackendService, useValue: { call } }, { provide: StorageService, useValue: storage }] });
		const service = TestBed.inject(PushService);
		await service.start('alice');
		expect(sw.requestSubscription).not.toHaveBeenCalled();
		await service.toggleDevice();
		sw.subscription = of(sub);
		expect(sw.requestSubscription).toHaveBeenCalledWith({ serverPublicKey: service.publicKey });
		expect(service.enabled()).toBeTrue();
		await service.stop();
		expect(call).toHaveBeenCalledWith(API.notifications.unsubscribe, { body: { endpoint: sub.endpoint } });
		expect(sub.unsubscribe).toHaveBeenCalled();
		expect(service.enabled()).toBeFalse();
	});
});
