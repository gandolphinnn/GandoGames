import { Component, input, model } from '@angular/core';
import { LangCode, LANGUAGES } from '@gandogames/shared/dto';
import { IonSelect, IonSelectOption } from '@ionic/angular';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
	imports: [IonSelect, IonSelectOption, TranslatePipe],
	selector: 'gg-language-picker',
	styleUrl: './language-picker.component.scss',
	template: `
		<ion-select [label]="'PROFILE.LANGUAGE' | translate" [value]="language()" [disabled]="disabled()" interface="popover"
			(ionChange)="language.set($event.detail.value)">
			@for (lang of languages; track lang.value) {
				<ion-select-option [value]="lang.value">{{ lang.text }}</ion-select-option>
			}
		</ion-select>
	`,
})
export class LanguagePickerComponent {
	public readonly languages = LANGUAGES;

	public readonly disabled = input(false);
	public readonly language = model.required<LangCode>();
}
