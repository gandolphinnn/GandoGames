import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProviderLoginRequest, RegisterRequest } from '@gandogames/shared/dto';
import { CredentialsFormComponent, LanguagePickerComponent, ProvidersComponent } from '@gandogames/components';
import { UserService, UrlService } from '@gandogames/services';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';


@Component({
	selector: 'gg-signup',
	host: { class: 'ion-page' },
	imports: [BASE_IMPORTS, CredentialsFormComponent, RouterLink, ProvidersComponent, LanguagePickerComponent],
	templateUrl: './signup.component.html',
	styleUrl: '../auth.scss',
})
export class SignupComponent {
	protected readonly user = inject(UserService);
	private readonly urlService = inject(UrlService);

	public readonly loading = signal(false);

	protected authenticateProvider(credential: Pick<ProviderLoginRequest, 'provider' | 'idToken'>): Promise<void> {
		return this.run(() => this.user.loginWithProvider({ ...credential, register: true }));
	}

	protected submit({ username, email, password }: RegisterRequest): Promise<void> {
		return this.run(() => this.user.register(username, email, password));
	}

	private async run(action: () => Promise<void>): Promise<void> {
		if (this.loading()) return;
		this.loading.set(true);
		try {
			await action();
			await this.urlService.getState(this.urlService.current().queryParams['returnUrl'] ?? 'games').navigate();
		} catch {
			// BackendService reports the error.
		} finally {
			this.loading.set(false);
		}
	}
}
