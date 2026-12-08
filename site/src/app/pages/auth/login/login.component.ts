import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { ReactiveFormsModule, FormGroup, FormControl, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { environment } from '../../../../environments/environment';
import { loadGoogleIdentity } from './google-identity';
import { UserService, UrlService } from '@gandogames/services';
import { IonButton, IonContent, IonInput } from '@ionic/angular';


@Component({
	selector: 'gg-login',
	host: { class: 'ion-page' },
	imports: [IonButton, IonContent, IonInput, ReactiveFormsModule, RouterLink, TranslatePipe],
	templateUrl: './login.component.html',
	styleUrl: './login.component.scss',
})
export class LoginComponent {
	private readonly auth = inject(UserService);
	private readonly urlService = inject(UrlService);

	protected readonly googleClientId = environment.googleClientId;
	private readonly googleButton = viewChild<ElementRef<HTMLElement>>('googleButton');
	protected readonly googleUnavailable = signal(false);
	private active = false;
	private buttonObserver?: ResizeObserver;

	public async ionViewDidEnter(): Promise<void> {
		this.active = true;
		const target = this.googleButton()?.nativeElement;
		if (!this.googleClientId || !target) return;
		this.googleUnavailable.set(false);
		try {
			const identity = await loadGoogleIdentity();
			if (!this.active) return;
			identity.initialize({
				client_id: this.googleClientId,
				nonce: crypto.randomUUID(),
				callback: ({ credential }) => {
					if (this.active && !this.loading() && credential) {
						void this.try(() => this.auth.loginWithGoogle(credential)).catch(() => {
							// BackendService already displays the authentication error.
						});
					}
				},
			});
			let renderedWidth = 0;
			const render = () => {
				const width = Math.min(400, target.clientWidth);
				if (!width || width === renderedWidth) return;
				renderedWidth = width;
				target.replaceChildren();
				identity.renderButton(target, { theme: 'outline', size: 'large', width, locale: this.auth.language() });
			};
			render();
			this.buttonObserver?.disconnect();
			this.buttonObserver = new ResizeObserver(render);
			this.buttonObserver.observe(target);
		} catch {
			this.googleUnavailable.set(true);
		}
	}

	public ionViewWillLeave(): void {
		this.active = false;
		this.buttonObserver?.disconnect();
	}

	public readonly form = new FormGroup({
		email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
		password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
	});

	public loading = signal(false);

	public async submit(): Promise<void> {
		if (this.form.invalid) return;
		const { email, password } = this.form.getRawValue();
		await this.try(() => this.auth.login(email, password));
	}

	public async continueAsGuest(): Promise<void> {
		await this.try(() => this.auth.loginAsGuest());
	}

	private async try(fn: () => Promise<void>): Promise<void> {
		this.loading.set(true);
		try {
			await fn();
			const returnUrl = this.urlService.current().queryParams['returnUrl'] ?? 'games';
			this.urlService.getState(returnUrl).navigate();
		} finally {
			this.loading.set(false);
		}
	}
}
