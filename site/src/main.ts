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


bootstrapApplication(App, appConfig)
	.catch((err) => console.error(err));
