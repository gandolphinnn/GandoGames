import { PushService } from '../../../services/push.service';
import { IonToggle } from '@ionic/angular';
import { Component, computed, inject, OnDestroy, signal, viewChild } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { IonCard, IonSegment, IonSegmentButton, ViewDidLeave } from '@ionic/angular';
import { DISPLAY_NAME_MAX_LENGTH, DISPLAY_NAME_MIN_LENGTH, GamePlayer, IconType, LangCode, PLAYER_ICONS, PlayerData, PlayerIcon, ProviderAddRequest, RegisterRequest, Theme } from '@gandogames/shared/dto';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';
import { UserService, ToastService, UrlService } from '@gandogames/services';
import { CredentialsFormComponent, LanguagePickerComponent, PlayerAvatarComponent, ProvidersComponent } from '@gandogames/components';

@Component({
	selector: 'gg-profile',
	host: { class: 'ion-page' },
	imports: [
		BASE_IMPORTS,
		IonToggle, IonCard, IonSegment, IonSegmentButton, PlayerAvatarComponent, LanguagePickerComponent, ProvidersComponent, CredentialsFormComponent,
	],
	templateUrl: './profile.component.html',
	styleUrl: './profile.component.scss',
})
export class ProfileComponent implements ViewDidLeave, OnDestroy {
	protected readonly push = inject(PushService);
	private readonly user = inject(UserService);
	private readonly urlService = inject(UrlService);
	private readonly toast = inject(ToastService);
	private readonly translate = inject(TranslateService);

	private readonly draft = signal<Partial<PlayerData> | null>(null);
	public readonly player = computed(() => {
		const saved = this.user.player();
		return saved ? { ...saved, ...this.draft() } : null;
	});

	private readonly pendingProfileData = computed(() => {
		const player = this.user.player();
		const preview = this.draft();
		if (!player || !preview) return null;

		const changes = { ...preview };
		if (changes.notifications?.gameInvite === player.notifications.gameInvite &&
			changes.notifications?.yourTurn === player.notifications.yourTurn) delete changes.notifications;
		if (changes.name !== undefined) changes.name = changes.name.trim();
		for (const key of Object.keys(changes) as (keyof PlayerData)[]) {
			if (changes[key] === player[key]) delete changes[key];
		}
		return Object.keys(changes).length ? changes : null;
	});

	public readonly hasPendingChanges = computed(() => this.pendingProfileData() !== null);
	protected readonly invalidName = computed(() => {
		const name = this.player()?.name?.trim();
		return name !== undefined && name !== this.user.player()?.name
			&& (name.length < DISPLAY_NAME_MIN_LENGTH || name.length > DISPLAY_NAME_MAX_LENGTH);
	});
	private readonly loading = signal(false);
	protected readonly busy = computed(() => this.push.busy() || this.loading());
	protected readonly language = this.user.language;
	protected readonly displayNameLimits = { min: DISPLAY_NAME_MIN_LENGTH, max: DISPLAY_NAME_MAX_LENGTH };
	private readonly credentialsForm = viewChild(CredentialsFormComponent);
	public readonly theme = this.user.theme;

	public readonly icons: PlayerIcon[] = PLAYER_ICONS.filter(i => !i.reserved);

	/** Leaving the page drops any unsaved preview, restoring the saved settings. */
	public ionViewDidLeave(): void {
		this.credentialsForm()?.reset();
		this.discardPreview();
	}

	public ngOnDestroy(): void {
		this.discardPreview();
	}

	private discardPreview(): void {
		if (!this.draft()) return;
		this.draft.set(null);
		this.user.setAppearancePreview(null);
	}

	public withIcon(player: GamePlayer, icon: IconType): GamePlayer {
		return { ...player, icon };
	}

	public setDisplayName(name: string): void {
		this.updatePreview({ name });
	}

	public setTheme(theme: string | number): void {
		this.updatePreview({ theme: theme as Theme });
	}

	public setIcon(iconId: IconType): void {
		this.updatePreview({ icon: iconId });
	}

	public setLanguage(lang: LangCode): void {
		this.updatePreview({ language: lang });
	}

	protected async toggleDevice(toggle: IonToggle): Promise<void> {
		await this.push.toggleDevice();
		// Ionic changes the control before the permission prompt or API request completes.
		toggle.checked = this.push.enabled();
	}

	protected setNotification(key: keyof PlayerData['notifications'], checked: boolean): void {
		const current = this.player();
		if (current) this.updatePreview({ notifications: { ...current.notifications, [key]: checked } });
	}

	private updatePreview(data: Partial<PlayerData>): void {
		const draft = { ...this.draft(), ...data };
		this.draft.set(draft);
		if (data.theme !== undefined || data.language !== undefined) {
			this.user.setAppearancePreview({ theme: draft.theme, language: draft.language });
		}
	}

	public async save(): Promise<void> {
		const changes = this.pendingProfileData();
		if (!changes || this.invalidName() || this.busy()) return;
		const draft = this.draft();
		this.loading.set(true);
		try {
			const saved = await this.user.updateProfile(changes);
			if (!saved || this.draft() !== draft) return;
			this.discardPreview();
			this.toast.success(this.translate.instant('PROFILE.SAVED') as string);
		} finally {
			this.loading.set(false);
		}
	}

	protected addCredentials(credentials: RegisterRequest): Promise<void> {
		return this.addMethod({ provider: 'credentials', ...credentials });
	}

	protected async addMethod(body: ProviderAddRequest): Promise<void> {
		if (this.busy()) return;
		this.loading.set(true);
		try {
			await this.user.addLoginMethod(body);
			this.credentialsForm()?.reset();
			this.toast.success(this.translate.instant('PROFILE.METHOD_ADDED') as string);
		} finally {
			this.loading.set(false);
		}
	}

	public async logout(): Promise<void> {
		if (this.busy()) return;
		const msg = this.translate.instant('PROFILE.LOGOUT_CONFIRM') as string;
		const confirmed = await this.toast.yesNo(msg).result;
		if (!confirmed || this.busy()) return;
		await this.user.logout();
		void this.urlService.buildState('login').navigate();
	}

	public async deleteAccount(): Promise<void> {
		if (this.busy()) return;
		const msg = this.translate.instant('PROFILE.DELETE_CONFIRM') as string;
		const confirmed = await this.toast.yesNo(msg).result;
		if (!confirmed || this.busy()) return;
		this.loading.set(true);
		try {
			await this.user.deleteAccount();
			await this.urlService.buildState('login').navigate();
		} finally {
			this.loading.set(false);
		}
	}
}
