import { Component, inject } from '@angular/core';
import { IonApp, IonMenu, IonRouterOutlet } from '@ionic/angular';

import { UserService } from '@gandogames/services';
import { Navigator, ToastComponent } from '@gandogames/components';

/** Root shell: overlay side menu + router outlet. The menu content lives in `gg-side-menu`. */
@Component({
	selector: 'gg-app',
	imports: [IonApp, IonMenu, IonRouterOutlet, Navigator, ToastComponent],
	templateUrl: './app.component.html',
})
export class App {
	protected readonly userService = inject(UserService);

	public readonly isLoggedIn = this.userService.isLoggedIn;
}
