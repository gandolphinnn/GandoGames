import { computed, effect, inject, Service, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { API, AuthResponse, GuestLoginRequest, LangCode, LANGUAGES, LoginRequest, Player, PlayerData, ProviderAddRequest, ProviderLoginRequest, RegisterRequest, Theme } from '@gandogames/shared/dto';
import { BackendService, StorageService } from '@gandogames/services';

@Service()
export class UserService {
	private readonly backend = inject(BackendService);
	private readonly storage = inject(StorageService);
	private readonly translate = inject(TranslateService);

	private readonly _user = signal<AuthResponse | null>(null);
	public readonly user = this._user.asReadonly();
	public readonly isLoggedIn = computed(() => this._user() !== null);
	public readonly role = computed(() => this.user()?.player.role ?? '');
	public readonly isAdmin = computed(() => this.role() === 'admin');

	/**
	 * Uncommitted profile changes (theme/language/icon), applied app-wide as a live
	 * preview through the theme/language effects. Persisted only by `saveProfile()`;
	 * `discardPreview()` reverts everything to the saved profile.
	 */
	private readonly _preview = signal<Partial<PlayerData> | null>(null);

	public readonly theme = computed(() => this._preview()?.theme ?? this.user()?.player.theme ?? 'dark');
	public readonly isDarkTheme = computed(() => this.theme() !== 'light');
	private readonly authLanguage = signal(this.storage.getString('authLanguage'));

	public readonly language = computed(() => {
		const preferred = LANGUAGES.find(option => option.value === this.authLanguage());
		return this._preview()?.language ?? this.user()?.player.language ?? preferred?.value ?? this.deviceLanguage();
	});
	public readonly locale = computed(() => LANGUAGES.find(l => l.value === this.language())?.locale ?? 'en-US');

	/** The player as it looks with the pending preview applied — what the profile UI renders. */
	public readonly previewedPlayer = computed<Player | null>(() => {
		const user = this.user();
		if (!user) return null;
		const preview = this._preview();
		return preview ? { ...user.player, ...preview } : user.player;
	});

	/** True when the preview differs from the saved profile — enables the Save button. */
	public readonly hasPendingChanges = computed(() => {
		const user = this.user();
		const preview = this._preview();
		if (!user || !preview) return false;
		return (Object.entries(preview) as [keyof PlayerData, PlayerData[keyof PlayerData]][])
			.some(([key, value]) => user.player[key] !== value);
	});

	//#region Init
	constructor() {
		effect(() => this.applyThemeToDom(this.theme()));
		effect(() => {
			const language = this.language();
			document.documentElement.lang = language;
			this.translate.use(language);
		});
	}

	public async init(): Promise<void> {
		try {
			const ticket = this.storage.getString('sessionTicket');
			if (!ticket) return; //! If there is not the sesssion ticket, don't log automatically as guest.

			const player = await this.backend.call(API.auth.check);
			this.setSession({ player: player, sessionTicket: ticket });
		} catch {
			this.storage.remove('sessionTicket');
			const guestId = this.storage.getString('guestId');
			if (!guestId) return;
			try {
				const request: GuestLoginRequest = { customId: guestId };
				const result = await this.backend.call(API.auth.guestLogin, { body: request });
				this.setSession(result);
			} catch {
				this.storage.remove('guestId');
			}
		}
	}
	//#endregion Init

	//#region Auth
	public setAuthLanguage(language: LangCode): void {
		this.storage.setString('authLanguage', language);
		this.authLanguage.set(language);
	}

	public async loginWithProvider(body: ProviderLoginRequest): Promise<void> {
		const result = await this.backend.call(API.auth.providerLogin, { body });
		this.setSession(result);
	}

	public async login(term: string, password: string): Promise<void> {
		const request: LoginRequest = { term, password };
		const result = await this.backend.call(API.auth.login, { body: request });
		this.setSession(result);
	}

	public async register(username: string, email: string, password: string): Promise<void> {
		const request: RegisterRequest = { username, email, password };
		const result = await this.backend.call(API.auth.register, { body: request });
		this.setSession(result);
	}

	public async loginAsGuest(): Promise<void> {
		let customId = this.storage.getString('guestId');
		if (!customId) {
			customId = typeof crypto.randomUUID === 'function'
				? crypto.randomUUID()
				: Array.from({ length: 4 }, () => Math.random().toString(36).slice(2)).join('-');
			this.storage.setString('guestId', customId);
		}
		const request: GuestLoginRequest = { customId };
		const result = await this.backend.call(API.auth.guestLogin, { body: request });
		this.setSession(result);
	}

	public logout(): void {
		this._user.set(null);
		this._preview.set(null);
		this.storage.remove('sessionTicket');
	}
	//#endregion Auth

	//#region Profile preview
	/** Stage profile changes as a live preview; nothing is sent to the API until `saveProfile()`. */
	public previewProfileData(data: Partial<PlayerData>): void {
		if (!this._user()) return;
		this._preview.update(preview => ({ ...preview, ...data }));
	}

	/** Drop the pending preview, reverting theme/language/icon to the saved profile. */
	public discardPreview(): void {
		this._preview.set(null);
	}

	/** Persist the pending preview in a single API call. On failure the preview is kept, so it can be retried. */
	public async saveProfile(displayName?: string): Promise<void> {
		const user = this._user();
		const preview = this._preview();
		if (!user || (!preview && !displayName)) return;
		const request: Partial<PlayerData> = { ...preview };
		if (displayName) request.name = displayName;
		const result = await this.backend.call(API.profile.update, { body: request });
		const current = this._user();
		if (current?.sessionTicket !== user.sessionTicket) return;
		this._user.set({ ...current, player: { ...current.player, ...result } });
		this._preview.set(null);
	}
	//#endregion Profile preview

	public async addLoginMethod(body: ProviderAddRequest): Promise<void> {
		const user = this._user();
		if (!user) return;
		const methods = await this.backend.call(API.profile.addMethod, { body });
		const current = this._user();
		if (current?.sessionTicket !== user.sessionTicket) return;
		if (current.player.type === 'guest') this.storage.remove('guestId');
		this._user.set({ ...current, player: { ...current.player, ...methods, type: 'user' } });
	}

	public async deleteAccount(): Promise<void> {
		const user = this._user();
		if (!user) return;
		await this.backend.call(API.profile.delete);
		if (this._user()?.sessionTicket !== user.sessionTicket) return;
		if (user.player.type === 'guest') this.storage.remove('guestId');
		this.logout();
	}

	private setSession(response: AuthResponse): void {
		// player.isGuest is the server's authoritative guest flag; derive AuthUser.isGuest from it
		// so the two never diverge (e.g. a guest restored via /auth/check stays a guest).
		this._user.set(response);
		this.storage.setString('sessionTicket', response.sessionTicket);
	}

	public deviceLanguage() {
		const preferred = navigator.languages?.length ? navigator.languages : [navigator.language];
		for (const tag of preferred) {
			const language = LANGUAGES.find(option => option.value === tag.toLowerCase().split('-')[0]);
			if (language) return language.value;
		}
		return 'en';
	}

	private applyThemeToDom(theme: Theme): void {
		if (theme === 'light') {
			document.documentElement.setAttribute('data-theme', 'light');
		} else {
			document.documentElement.removeAttribute('data-theme');
		}
	}
}
