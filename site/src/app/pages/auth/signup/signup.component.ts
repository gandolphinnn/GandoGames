import { Component, inject, signal } from '@angular/core';
import { ReactiveFormsModule, FormGroup, FormControl, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { lockClosedOutline, mailOutline, personOutline } from 'ionicons/icons';
import { ProviderLoginRequest } from '@gandogames/shared/dto';
import { TranslatePipe } from '@ngx-translate/core';
import { LanguagePickerComponent, ProvidersComponent } from '@gandogames/components';
import { UserService, UrlService } from '@gandogames/services';
import { IonButton, IonContent, IonInput, IonInputPasswordToggle, IonIcon } from '@ionic/angular';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';


@Component({
	selector: 'gg-signup',
	host: { class: 'ion-page' },
	imports: [BASE_IMPORTS, IonInput, IonInputPasswordToggle, ReactiveFormsModule, RouterLink, ProvidersComponent, LanguagePickerComponent],
	templateUrl: './signup.component.html',
	styleUrl: '../auth.scss',
})
export class SignupComponent {
	protected readonly auth = inject(UserService);
	private readonly urlService = inject(UrlService);

	protected readonly lockClosedOutline = lockClosedOutline;
	protected readonly mailOutline = mailOutline;
	protected readonly personOutline = personOutline;

	public readonly form = new FormGroup({
		username: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
		email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
		password: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(6)] }),
	});

	public readonly loading = signal(false);

	protected authenticateProvider(credential: Pick<ProviderLoginRequest, 'provider' | 'idToken'>): Promise<void> {
		return this.run(() => this.auth.loginWithProvider({ ...credential, register: true }));
	}

	public async submit(): Promise<void> {
		this.form.markAllAsTouched();
		if (this.form.invalid) return;
		const { username, email, password } = this.form.getRawValue();
		await this.run(() => this.auth.register(username, email, password));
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
