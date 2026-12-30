import { computed, effect, inject, Service, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { API, AuthResponse, LangCode, LANGUAGES, LoginRequest, Player, PlayerData, ProviderAddRequest, ProviderAddResponse, ProviderLoginRequest, RegisterRequest, Theme } from '@gandogames/shared/dto';
import { BackendService, StorageService } from '@gandogames/services';

@Service()
export class UserService {
	private readonly backend = inject(BackendService);
	private readonly storage = inject(StorageService);
	private readonly translate = inject(TranslateService);

	private readonly _player = signal<Player | null>(null);
	public readonly player = this._player.asReadonly();
	public readonly id = computed(() => this.player()?.id ?? '');
	public readonly isLoggedIn = computed(() => this.player() !== null);
	public readonly role = computed(() => this.player()?.role ?? '');
	public readonly isAdmin = computed(() => this.role() === 'admin');

	private readonly appearancePreview = signal<Partial<Pick<PlayerData, 'theme' | 'language'>> | null>(null);

	public readonly theme = computed(() => this.appearancePreview()?.theme ?? this.player()?.theme ?? 'dark');
	private readonly authLanguage = signal<string | null>(null);

	public readonly language = computed(() => {
		const preferred = LANGUAGES.find(option => option.value === this.authLanguage());
		return this.appearancePreview()?.language ?? this.player()?.language ?? preferred?.value ?? this.deviceLanguage();
	});
	public readonly locale = computed(() => LANGUAGES.find(l => l.value === this.language())?.locale ?? 'en-US');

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
		this.authLanguage.set(await this.storage.getString('authLanguage'));
		try {
			const ticket = await this.storage.getString('sessionTicket');
			if (!ticket) return;

			const player = await this.backend.call(API.auth.check);
			await this.setSession({ player, sessionTicket: ticket });
		} catch {
			await this.storage.remove('sessionTicket');
		}
	}
	//#endregion Init

	//#region Auth
	public setAuthLanguage(language: LangCode): void {
		void this.storage.setString('authLanguage', language);
		this.authLanguage.set(language);
	}

	public async loginWithProvider(body: ProviderLoginRequest): Promise<void> {
		const result = await this.backend.call(API.auth.providerLogin, { body });
		await this.setSession(result);
	}

	public async login(term: string, password: string): Promise<void> {
		const request: LoginRequest = { term, password };
		const result = await this.backend.call(API.auth.login, { body: request });
		await this.setSession(result);
	}

	public async register(username: string, email: string, password: string): Promise<void> {
		const request: RegisterRequest = { username, email, password };
		const result = await this.backend.call(API.auth.register, { body: request });
		await this.setSession(result);
	}

	public async logout(): Promise<void> {
		this._player.set(null);
		this.appearancePreview.set(null);
		await this.storage.remove('sessionTicket');
	}
	//#endregion Auth

	/** Applies the profile page's optional appearance overrides to the whole site. */
	public setAppearancePreview(appearance: Partial<Pick<PlayerData, 'theme' | 'language'>> | null): void {
		this.appearancePreview.set(appearance);
	}

	public async updateProfile(body: Partial<PlayerData>): Promise<boolean> {
		const player = this.player();
		if (!player) return false;

		const sessionTicket = this.storage.sessionTicket;
		const result = await this.backend.call(API.profile.update, { body });
		const current = this.player();
		if (current?.id !== player.id || this.storage.sessionTicket !== sessionTicket) return false;

		this._player.set({ ...current, ...result });
		return true;
	}

	public async addLoginMethod(body: ProviderAddRequest): Promise<void> {
		const player = this.player();
		if (!player) return;
		const methods: ProviderAddResponse = await this.backend.call(API.profile.addMethod, { body });
		this._player.set({ ...player, ...methods });
	}

	public async deleteAccount(): Promise<void> {
		const player = this._player();
		if (!player) return;
		await this.backend.call(API.profile.delete);
		await this.logout();
	}

	private async setSession(response: AuthResponse): Promise<void> {
		const saved = this.storage.setString('sessionTicket', response.sessionTicket);
		this._player.set(response.player);
		await saved;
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
