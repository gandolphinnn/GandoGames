import { Component, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { addIcons } from 'ionicons';
import { logOutOutline, moonOutline, sunnyOutline, trashOutline } from 'ionicons/icons';
import { TranslateService } from '@ngx-translate/core';
import { IonCard, IonSegment, IonSegmentButton, ViewDidLeave } from '@ionic/angular';
import { DISPLAY_NAME_MAX_LENGTH, DISPLAY_NAME_MIN_LENGTH, GamePlayer, IconType, LangCode, PLAYER_ICONS, PlayerIcon, ProviderAddRequest, USERNAME_REGEX } from '@gandogames/shared/dto';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';
import { UserService, ToastService, UrlService } from '@gandogames/services';
import { LanguagePickerComponent, PlayerAvatarComponent, ProvidersComponent } from '@gandogames/components';

@Component({
	selector: 'gg-profile',
	host: { class: 'ion-page' },
	imports: [
		BASE_IMPORTS,
		IonCard, IonSegment, IonSegmentButton, PlayerAvatarComponent, LanguagePickerComponent, ProvidersComponent, ReactiveFormsModule,
	],
	templateUrl: './profile.component.html',
	styleUrl: './profile.component.scss',
})
export class ProfileComponent implements ViewDidLeave {
	private readonly userService = inject(UserService);
	private readonly urlService = inject(UrlService);
	private readonly toast = inject(ToastService);
	private readonly translate = inject(TranslateService);

	/** The player with the pending preview applied — everything on this page renders from it. */
	public readonly player = this.userService.previewedPlayer;
	protected readonly draftName = signal<string | null>(null);
	protected readonly changedName = computed(() => {
		const name = this.draftName()?.trim();
		return name === this.player()?.name ? undefined : name;
	});
	protected readonly invalidName = computed(() => {
		const name = this.changedName();
		return name !== undefined && (name.length < DISPLAY_NAME_MIN_LENGTH || name.length > DISPLAY_NAME_MAX_LENGTH);
	});
	public readonly hasPendingChanges = computed(() => this.userService.hasPendingChanges() || this.changedName() !== undefined);
	public readonly saving = signal(false);
	public readonly deleting = signal(false);
	protected readonly linking = signal(false);
	protected readonly busy = computed(() => this.saving() || this.linking() || this.deleting());
	protected readonly language = this.userService.language;
	protected readonly maxDisplayNameLength = DISPLAY_NAME_MAX_LENGTH;
	protected readonly credentialsForm = new FormGroup({
		username: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(USERNAME_REGEX)] }),
		email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
		password: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(6), Validators.maxLength(100)] }),
	});
	public readonly isDark = this.userService.isDarkTheme;

	public readonly icons: PlayerIcon[] = PLAYER_ICONS.filter(i => !i.reserved);

	constructor() {
		addIcons({ logOutOutline, moonOutline, sunnyOutline, trashOutline });
	}

	/** Leaving the page drops any unsaved preview, restoring the saved settings. */
	public ionViewDidLeave(): void {
		this.draftName.set(null);
		this.credentialsForm.reset();
		this.userService.discardPreview();
	}

	public withIcon(player: GamePlayer, icon: IconType): GamePlayer {
		return { ...player, icon };
	}

	public setTheme(theme: string | number): void {
		this.userService.previewProfileData({ theme: theme as 'light' | 'dark' });
	}

	public setIcon(iconId: IconType): void {
		this.userService.previewProfileData({ icon: iconId });
	}

	public setLanguage(lang: LangCode): void {
		this.userService.previewProfileData({ language: lang });
	}

	public async save(): Promise<void> {
		if (!this.hasPendingChanges() || this.invalidName() || this.busy()) return;
		this.saving.set(true);
		try {
			await this.userService.saveProfile(this.changedName());
			this.draftName.set(null);
			this.toast.success(this.translate.instant('PROFILE.SAVED') as string);
		} catch {
			// BackendService has already displayed the error.
		} finally {
			this.saving.set(false);
		}
	}

	protected async addCredentials(): Promise<void> {
		this.credentialsForm.markAllAsTouched();
		if (this.credentialsForm.invalid) return;
		await this.addMethod({ provider: 'credentials', ...this.credentialsForm.getRawValue() });
	}

	protected async addMethod(body: ProviderAddRequest): Promise<void> {
		if (this.busy()) return;
		this.linking.set(true);
		try {
			await this.userService.addLoginMethod(body);
			this.credentialsForm.reset();
			this.toast.success(this.translate.instant('PROFILE.METHOD_ADDED') as string);
		} catch {
			// BackendService has already displayed the error.
		} finally {
			this.linking.set(false);
		}
	}

	public async logout(): Promise<void> {
		if (this.busy()) return;
		const msg = this.translate.instant('PROFILE.LOGOUT_CONFIRM') as string;
		const confirmed = await this.toast.yesNo(msg).result;
		if (!confirmed || this.busy()) return;
		this.userService.logout();
		void this.urlService.buildState('login').navigate();
	}

	public async deleteAccount(): Promise<void> {
		if (this.busy()) return;
		const msg = this.translate.instant('PROFILE.DELETE_CONFIRM') as string;
		const confirmed = await this.toast.yesNo(msg).result;
		if (!confirmed || this.busy()) return;
		this.deleting.set(true);
		try {
			await this.userService.deleteAccount();
			await this.urlService.buildState('login').navigate();
		} catch {
			// BackendService has already displayed the error.
		} finally {
			this.deleting.set(false);
		}
	}
}
