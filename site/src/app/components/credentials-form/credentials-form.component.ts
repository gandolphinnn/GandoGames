import { Component, effect, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH, RegisterRequest, USERNAME_MAX_LENGTH, USERNAME_MIN_LENGTH, USERNAME_REGEX } from '@gandogames/shared/dto';
import { IonButton, IonIcon, IonInput, IonInputPasswordToggle } from '@ionic/angular';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
	selector: 'gg-credentials-form',
	imports: [IonButton, IonIcon, IonInput, IonInputPasswordToggle, ReactiveFormsModule, TranslatePipe],
	templateUrl: './credentials-form.component.html',
	styleUrl: './credentials-form.component.scss',
})
export class CredentialsFormComponent {
	public readonly submitLabel = input.required<string>();
	public readonly disabled = input(false);
	public readonly credentialsSubmit = output<RegisterRequest>();

	protected readonly usernameLimits = { min: USERNAME_MIN_LENGTH, max: USERNAME_MAX_LENGTH };
	protected readonly passwordLimits = { min: PASSWORD_MIN_LENGTH, max: PASSWORD_MAX_LENGTH };

	protected readonly form = new FormGroup({
		username: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(USERNAME_REGEX)] }),
		email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
		password: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH), Validators.maxLength(PASSWORD_MAX_LENGTH)] }),
	});

	constructor() {
		effect(() => {
			if (this.disabled()) this.form.disable({ emitEvent: false });
			else this.form.enable({ emitEvent: false });
		});
	}

	public reset(): void {
		this.form.reset();
	}

	protected submit(): void {
		if (this.disabled()) return;
		this.form.markAllAsTouched();
		if (this.form.valid) this.credentialsSubmit.emit(this.form.getRawValue());
	}
}
