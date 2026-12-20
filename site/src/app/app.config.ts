import { provideServiceWorker } from '@angular/service-worker';
import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners, provideZoneChangeDetection } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeIt from '@angular/common/locales/it';
import localeEn from '@angular/common/locales/en';
import { provideHttpClient, withXhr } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { provideIonicAngular } from '@ionic/angular';
import { provideTranslateService } from '@ngx-translate/core';

import { RoomService, UserService } from '@gandogames/services';
import { routes } from './app.routes';
import { StaticTranslateLoader } from '../i18n/translate-loader';


registerLocaleData(localeIt, 'it-IT');
registerLocaleData(localeEn, 'en-US');

export const appConfig: ApplicationConfig = {
	providers: [
		provideBrowserGlobalErrorListeners(),
		provideServiceWorker('service-worker.js', { registrationStrategy: 'registerImmediately' }),
		provideZoneChangeDetection({ eventCoalescing: true }),
		provideRouter(routes),
		provideHttpClient(withXhr()),
		provideIonicAngular(),
		provideTranslateService({
			fallbackLang: 'en',
			loader: StaticTranslateLoader,
		}),
		provideAppInitializer(async () => {
			const user = inject(UserService);
			const rooms = inject(RoomService);
			await user.init();
			// Populate the "Active Rooms" menu app-wide at startup; don't block bootstrap on it.
			if (user.player()) void rooms.loadRooms();
		}),
	]
};
