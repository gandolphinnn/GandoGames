import { inject } from '@angular/core';
import { CanActivateFn } from '@angular/router';
import { UserService, UrlService } from '@gandogames/services';

export const noAuthGuard: CanActivateFn = () => {
	const user = inject(UserService);
	const urlService = inject(UrlService);
	return !user.isLoggedIn() || urlService.buildState('games').urlTree;
};
