import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, RouterStateSnapshot } from '@angular/router';
import { UserService, UrlService } from '@gandogames/services';

export const authGuard: CanActivateFn = (_route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => {
	const user = inject(UserService);
	const urlService = inject(UrlService);
	return user.isLoggedIn() || urlService.buildState('login', { returnUrl: state.url }).urlTree;
};
