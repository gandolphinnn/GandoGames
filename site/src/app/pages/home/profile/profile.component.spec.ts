import { TestBed } from '@angular/core/testing';
import { BackendService, StorageService, ToastService, UrlService, UserService } from '@gandogames/services';
import { API, AuthResponse } from '@gandogames/shared/dto';
import { provideTranslateService } from '@ngx-translate/core';
import { ProfileComponent } from './profile.component';

const account: AuthResponse = {
	sessionTicket: 'test-ticket',
	player: {
		id: 'alice', entityId: 'player-entity', name: 'Alice', type: 'user', role: '',
		icon: 'profile', theme: 'dark', notifications: { gameInvite: true, yourTurn: true }, language: 'en',
	},
};

describe('ProfileComponent preview', () => {
	let profile: ProfileComponent;
	let user: UserService;
	let call: jasmine.Spy;
	let nameInput: HTMLInputElement;

	beforeEach(async () => {
		call = jasmine.createSpy('BackendService.call').and.resolveTo(account);
		TestBed.configureTestingModule({
			imports: [ProfileComponent],
			providers: [
				UserService,
				StorageService,
				provideTranslateService(),
				{ provide: BackendService, useValue: { call } },
				{ provide: ToastService, useValue: { success: jasmine.createSpy('success') } },
				{ provide: UrlService, useValue: {} },
			],
		}).overrideComponent(ProfileComponent, { set: {
			imports: [],
			template: '<input #name [value]="player()?.name" (input)="setDisplayName(name.value)">',
		} });

		user = TestBed.inject(UserService);
		await user.login('alice', 'password');
		call.calls.reset();
		const fixture = TestBed.createComponent(ProfileComponent);
		fixture.detectChanges();
		profile = fixture.componentInstance;
		nameInput = fixture.nativeElement.querySelector('input');
	});

	afterEach(() => localStorage.removeItem('gg_session_ticket'));

	function enterName(name: string): void {
		nameInput.value = name;
		nameInput.dispatchEvent(new Event('input'));
	}

	it('previews the name and avatar locally and applies theme and language site-wide', () => {
		enterName('New name');
		profile.setIcon('pizza');
		profile.setTheme('light');
		profile.setLanguage('it');

		expect(profile.player()).toEqual(jasmine.objectContaining({ name: 'New name', icon: 'pizza' }));
		expect(user.player()).toEqual(account.player);
		expect(user.theme()).toBe('light');
		expect(user.language()).toBe('it');
		expect(profile.hasPendingChanges()).toBeTrue();
		expect(call).not.toHaveBeenCalled();
	});

	it('restores the saved profile and appearance when leaving the page', () => {
		enterName('New name');
		profile.setTheme('light');
		profile.setLanguage('it');

		profile.ionViewDidLeave();

		expect(profile.player()).toEqual(account.player);
		expect(user.theme()).toBe('dark');
		expect(user.language()).toBe('en');
		expect(profile.hasPendingChanges()).toBeFalse();
	});

	it('skips saving when the trimmed name and preferences match the saved profile', async () => {
		enterName(' Alice ');
		profile.setTheme('dark');

		await profile.save();

		expect(profile.hasPendingChanges()).toBeFalse();
		expect(call).not.toHaveBeenCalled();
	});

	it('saves the trimmed name and changed preferences in one request', async () => {
		enterName(' New name ');
		profile.setIcon('pizza');
		profile.setTheme('dark');
		call.and.resolveTo({ name: 'New name', icon: 'pizza', theme: 'dark', language: 'en' });

		await profile.save();

		expect(call).toHaveBeenCalledOnceWith(API.profile.update, { body: { name: 'New name', icon: 'pizza' } });
		expect(user.player()?.name).toBe('New name');
		expect(user.player()?.icon).toBe('pizza');
		expect(profile.hasPendingChanges()).toBeFalse();
	});

	it('keeps the name and preferences in preview when the API fails', async () => {
		enterName('Draft name');
		profile.setIcon('pizza');
		call.and.rejectWith(new Error('Save failed'));

		await expectAsync(profile.save()).toBeRejectedWithError('Save failed');

		expect(profile.player()).toEqual(jasmine.objectContaining({ name: 'Draft name', icon: 'pizza' }));
		expect(user.player()).toEqual(account.player);
		expect(profile.hasPendingChanges()).toBeTrue();
	});

	it('does not send an invalid name even if a preference also changed', async () => {
		enterName('x');
		profile.setIcon('pizza');

		await profile.save();

		expect(call).not.toHaveBeenCalled();
		expect(profile.hasPendingChanges()).toBeTrue();
	});
});
