import { authGuard } from '../../guards/auth.guard';
import { Routes } from '@angular/router';
import { adminGuard } from '../../guards/admin.guard';

const protectedRoutes: Routes = [
	{
		path: 'admin',
		loadComponent: () => import('./admin/admin.component').then((m) => m.AdminComponent),
		canActivate: [adminGuard],
		loadChildren: () => import('./admin/admin.routes').then((m) => m.ADMIN_ROUTES),
	},
	{
		path: 'profile',
		loadComponent: () => import('./profile/profile.component').then((m) => m.ProfileComponent),
	},
	{
		path: 'social',
		loadComponent: () => import('./social/social.component').then((m) => m.SocialComponent),
	},
	{
		path: 'rooms/list',
		loadComponent: () => import('./rooms/list/room-list.component').then((m) => m.RoomListComponent),
	},
	{
		path: 'rooms/new',
		loadComponent: () => import('./rooms/new/room-new.component').then((m) => m.RoomNewComponent),
	},
	{
		path: 'room/:roomId',
		loadComponent: () => import('./room/room.component').then((m) => m.RoomComponent),
	},
	{
		path: 'play/:gameId',
		loadComponent: () => import('./play/play.component').then((m) => m.PlayComponent),
	},
];

export const HOME_ROUTES: Routes = [
	{
		path: '',
		pathMatch: 'full',
		loadComponent: () => import('../welcome/welcome.component').then((m) => m.WelcomeComponent),
	},
	{ path: '', canActivateChild: [authGuard], children: protectedRoutes },
];
