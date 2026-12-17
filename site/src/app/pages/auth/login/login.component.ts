import { Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, ReactiveFormsModule, FormGroup, FormControl, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { IonInput, IonInputPasswordToggle } from '@ionic/angular';

import { ProviderLoginRequest } from '@gandogames/shared/dto';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';
import { UserService, UrlService } from '@gandogames/services';
import { LanguagePickerComponent, ProvidersComponent } from '@gandogames/components';


function validateLoginTerm(control: AbstractControl<string>): ValidationErrors | null {
	const term = control.value.trim();
	if (!term) return { required: true };
	if (term.includes('@')) return Validators.email(control);
	return term.length >= 4 && term.length <= 20 ? null : { usernameLength: true };
}

@Component({
	selector: 'gg-login',
	host: { class: 'ion-page' },
	imports: [BASE_IMPORTS, IonInput, IonInputPasswordToggle, ReactiveFormsModule, RouterLink, ProvidersComponent, LanguagePickerComponent],
	templateUrl: './login.component.html',
	styleUrl: '../auth.scss',
})
export class LoginComponent {
	protected readonly user = inject(UserService);
	private readonly urlService = inject(UrlService);

	public readonly form = new FormGroup({
		term: new FormControl('', { nonNullable: true, validators: [validateLoginTerm] }),
		password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
	});

	private readonly term = toSignal(this.form.controls.term.valueChanges, { initialValue: this.form.controls.term.value });
	protected readonly isEmail = computed(() => this.term().includes('@'));
	public readonly loading = signal(false);

	protected authenticateProvider(credential: Pick<ProviderLoginRequest, 'provider' | 'idToken'>): Promise<void> {
		return this.run(() => this.user.loginWithProvider({ ...credential, register: false }));
	}

	public async submit(): Promise<void> {
		this.form.markAllAsTouched();
		if (this.form.invalid) return;
		const { term, password } = this.form.getRawValue();
		await this.run(() => this.user.login(term.trim(), password));
	}

	public async continueAsGuest(): Promise<void> {
		await this.run(() => this.user.loginAsGuest());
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
