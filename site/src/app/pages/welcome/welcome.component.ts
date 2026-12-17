import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BASE_IMPORTS } from '@gandogames/lib/ion-imports';
import { UserService } from '@gandogames/services';

@Component({
	selector: 'gg-welcome',
	host: { class: 'ion-page' },
	imports: [BASE_IMPORTS, RouterLink],
	styleUrl: './welcome.component.scss',
	templateUrl: './welcome.component.html',
})
export class WelcomeComponent {
	protected readonly player = inject(UserService).player;
}
