import { Component, inject, signal } from '@angular/core';
import { ReactiveFormsModule, FormGroup, FormControl, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { lockClosedOutline, mailOutline } from 'ionicons/icons';
import { ProviderLoginRequest } from '@gandogames/shared/dto';

import { IonInput, IonInputPasswordToggle } from '@ionic/angular';
import { UserService, UrlService } from '@gandogames/services';
import { LanguagePickerComponent, ProvidersComponent } from '@gandogames/components';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';


@Component({
	selector: 'gg-login',
	host: { class: 'ion-page' },
	imports: [BASE_IMPORTS, IonInput, IonInputPasswordToggle, ReactiveFormsModule, RouterLink, ProvidersComponent, LanguagePickerComponent],
	templateUrl: './login.component.html',
	styleUrl: '../auth.scss',
})
export class LoginComponent {
	protected readonly auth = inject(UserService);
	private readonly urlService = inject(UrlService);

	protected readonly lockClosedOutline = lockClosedOutline;
	protected readonly mailOutline = mailOutline;

	public readonly form = new FormGroup({
		email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
		password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
	});

	public readonly loading = signal(false);

	protected authenticateProvider(credential: Pick<ProviderLoginRequest, 'provider' | 'idToken'>): Promise<void> {
		return this.run(() => this.auth.loginWithProvider({ ...credential, register: false }));
	}

	public async submit(): Promise<void> {
		this.form.markAllAsTouched();
		if (this.form.invalid) return;
		const { email, password } = this.form.getRawValue();
		await this.run(() => this.auth.login(email, password));
	}

	public async continueAsGuest(): Promise<void> {
		await this.run(() => this.auth.loginAsGuest());
	}

	private async run(fn: () => Promise<void>): Promise<void> {
		if (this.loading()) return;
		this.loading.set(true);
		try {
			await fn();
			const returnUrl = this.urlService.current().queryParams['returnUrl'] ?? 'games';
			await this.urlService.getState(returnUrl).navigate();
		} catch {
			// BackendService reports the error.
		} finally {
			this.loading.set(false);
		}
	}
}
