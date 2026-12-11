import { AfterViewInit, Component, ElementRef, OnDestroy, inject, input, output, signal, viewChild } from '@angular/core';
import { ProviderCredential, ProviderId } from '@gandogames/shared/dto';
import { TranslatePipe } from '@ngx-translate/core';
import { environment } from '../../../environments/environment';
import { loadGoogleIdentity } from './google-identity';
import { loadFacebookIdentity } from './facebook-identity';
import { IonButton, IonSpinner } from '@ionic/angular';

@Component({
	imports: [TranslatePipe, IonButton, IonSpinner],
	selector: 'gg-providers',
	styleUrl: './providers.component.scss',
	templateUrl: './providers.component.html',
})
export class ProvidersComponent implements AfterViewInit, OnDestroy {
	public readonly method = input.required<'login' | 'register'>();
	public readonly loading = input(false);
	public readonly locale = input('en');
	public readonly providerClick = output<ProviderId>();
	public readonly credential = output<ProviderCredential>();

	protected readonly facebookAppId = environment.facebookAppId;
	protected readonly facebookLoading = signal(!!this.facebookAppId);
	protected readonly facebookUnavailable = signal(false);
	private facebook?: Awaited<ReturnType<typeof loadFacebookIdentity>>;

	protected readonly googleClientId = environment.googleClientId;
	protected readonly googleLoading = signal(!!this.googleClientId);
	protected readonly googleUnavailable = signal(false);
	private readonly googleButton = viewChild<ElementRef<HTMLElement>>('googleButton');
	private destroyed = false;
	private buttonObserver?: ResizeObserver;

	public async ngAfterViewInit(): Promise<void> {
		void this.initializeFacebook();
		const target = this.googleButton()?.nativeElement;
		if (!this.googleClientId || !target) return;
		try {
			const identity = await loadGoogleIdentity();
			if (this.destroyed) return;
			identity.initialize({
				client_id: this.googleClientId,
				nonce: crypto.randomUUID(),
				callback: ({ credential }) => {
					if (!this.destroyed && !this.loading() && credential) {
						this.credential.emit({ provider: 'google', idToken: credential });
					}
				},
			});
			let renderedWidth = 0;
			const render = () => {
				const width = Math.min(400, target.clientWidth);
				if (!width || width === renderedWidth) return;
				target.replaceChildren();
				identity.renderButton(target, {
					theme: 'outline',
					size: 'large',
					width,
					locale: this.locale(),
					text: this.method() === 'register' ? 'signup_with' : 'signin_with',
					click_listener: () => {
						if (!this.destroyed && !this.loading()) this.providerClick.emit('google');
					},
				});
				renderedWidth = width;
			};
			render();
			this.buttonObserver = new ResizeObserver(render);
			this.buttonObserver.observe(target);
		} catch {
			if (!this.destroyed) this.googleUnavailable.set(true);
		} finally {
			if (!this.destroyed) this.googleLoading.set(false);
		}
	}

	private async initializeFacebook(): Promise<void> {
		if (!this.facebookAppId) return;
		try {
			this.facebook = await loadFacebookIdentity(this.facebookAppId);
		} catch {
			if (!this.destroyed) this.facebookUnavailable.set(true);
		} finally {
			if (!this.destroyed) this.facebookLoading.set(false);
		}
	}

	protected loginWithFacebook(): void {
		if (!this.facebook || this.loading()) return;
		this.providerClick.emit('facebook');
		try {
			this.facebook.login(response => {
				const accessToken = response?.authResponse?.accessToken;
				if (!this.destroyed && !this.loading() && accessToken) {
					this.credential.emit({ provider: 'facebook', accessToken });
				}
			});
		} catch {
			this.facebookUnavailable.set(true);
		}
	}

	public ngOnDestroy(): void {
		this.destroyed = true;
		this.buttonObserver?.disconnect();
	}
}
