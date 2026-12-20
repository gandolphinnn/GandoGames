import { bootstrapApplication } from '@angular/platform-browser';
import { addIcons } from 'ionicons';
import {
	add, alertCircle, arrowBack, arrowForward, arrowForwardCircle,
	chatbubbles, checkmark, checkmarkCircle, chevronForward, close, colorPaletteOutline, contrastOutline, copy,
	dice, fileTray, flash, gameController, globe, helpCircle, informationCircle,
	languageOutline, link, listOutline, lockClosed, lockClosedOutline, logInOutline, logoGithub, logOutOutline,
	mailOutline, moon, moonOutline, people, personAdd, personCircle, personOutline, personRemove, ribbon,
	send, settingsOutline, sunny, sunnyOutline,
	trash, trashOutline, warning,
} from 'ionicons/icons';
import { appConfig } from './app/app.config';
import { App } from './app/app.component';

addIcons({
	add, alertCircle, arrowBack, arrowForward, arrowForwardCircle,
	chatbubbles, checkmark, checkmarkCircle, chevronForward, close, colorPaletteOutline, contrastOutline, copy,
	dice, fileTray, flash, gameController, globe, helpCircle, informationCircle,
	languageOutline, link, listOutline, lockClosed, lockClosedOutline, logInOutline, logoGithub, logOutOutline,
	mailOutline, moon, moonOutline, people, personAdd, personCircle, personOutline, personRemove, ribbon,
	send, settingsOutline, sunny, sunnyOutline,
	trash, trashOutline, warning,
});


bootstrapApplication(App, appConfig).catch(console.error);

if ('serviceWorker' in navigator) {
	const sw = navigator.serviceWorker;
	const ping = () => sw.controller?.postMessage({ type: 'GG_PING' });
	sw.addEventListener('message', event => {
		if (event.source === sw.controller && event.data?.type === 'GG_READY') {
			console.info('[GandoGames] Service Worker attivo e funzionante.');
		}
	});
	sw.addEventListener('controllerchange', ping);
	ping();
}
