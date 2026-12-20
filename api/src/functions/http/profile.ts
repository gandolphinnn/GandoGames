import { PlayFabAdmin, PlayFabServer } from 'playfab-sdk';
import { API, DISPLAY_NAME_MAX_LENGTH, DISPLAY_NAME_MIN_LENGTH, ErrorCode, GandoError, LANGUAGES, PLAYER_ICONS } from '@gandogames/shared/dto';
import { Auth, changePush } from '@gandogames/services';
import { InnerFunction, pfPromise, registerEndpoint } from '../..';

const profileUpdateInner: InnerFunction<typeof API.profile.update> = async (body, _params, notifier, player) => {
	if (!body || typeof body !== 'object' || Array.isArray(body)) throw new Error(ErrorCode.InvalidData);
	if (body.icon !== undefined && !PLAYER_ICONS.some(icon => icon.id === body.icon && !icon.reserved)) {
		throw new GandoError(ErrorCode.InvalidIcon, 400);
	}
	if (body.language !== undefined && !LANGUAGES.some(language => language.value === body.language)) {
		throw new GandoError(ErrorCode.InvalidLanguage, 400);
	}
	if (body.theme !== undefined && body.theme !== 'light' && body.theme !== 'dark') {
		throw new GandoError(ErrorCode.InvalidData, 400);
	}
	const prefs = body.notifications;
	if (prefs !== undefined && (typeof prefs?.gameInvite !== 'boolean' || typeof prefs?.yourTurn !== 'boolean'))
		throw new GandoError(ErrorCode.InvalidData, 400);
	const requestedName = typeof body.name === 'string' ? body.name.trim() : undefined;
	if (body.name !== undefined && (!requestedName || requestedName.length < DISPLAY_NAME_MIN_LENGTH
		|| requestedName.length > DISPLAY_NAME_MAX_LENGTH)) {
		throw new GandoError(ErrorCode.InvalidName, 400);
	}

	notifier.errorCode = 500;
	let name = player.name;
	if (requestedName !== undefined && requestedName !== name) {
		const updated = await pfPromise<PlayFabAdminModels.UpdateUserTitleDisplayNameResult>(
			cb => PlayFabAdmin.UpdateUserTitleDisplayName({ PlayFabId: player.id, DisplayName: requestedName }, cb),
		);
		if (updated.DisplayName !== undefined && updated.DisplayName !== requestedName) {
			notifier.errorCode = 400;
			throw new Error(ErrorCode.InvalidName);
		}
		name = updated.DisplayName ?? requestedName;
	}

	const { theme, icon, language } = body;
	const data: Record<string, string> = {};
	if (theme !== undefined) data['theme'] = theme;
	if (icon !== undefined) data['icon'] = icon;
	if (language !== undefined) data['language'] = language;
	if (Object.keys(data).length > 0) {
		await pfPromise<PlayFabServerModels.UpdateUserDataResult>(
			cb => PlayFabServer.UpdateUserData({ PlayFabId: player.id, Data: data }, cb),
		);
	}

	const notifications = prefs === undefined ? player.notifications :
		{ gameInvite: prefs.gameInvite, yourTurn: prefs.yourTurn };
	if (prefs !== undefined) await changePush(player.id, data => { data.preferences = notifications; });

	return {
		name,
		notifications,
		theme: theme ?? player.theme,
		icon: icon ?? player.icon,
		language: language ?? player.language,
	};
};

const profileAddMethodInner: InnerFunction<typeof API.profile.addMethod> = async (body, _params, notifier, player) => {
	body.provider == 'credentials'
		? Auth.credentialsConnect(body.username, body.email, body.password)
		: Auth.providerConnect(body.idToken, body.provider);

	const { UserInfo } = await pfPromise<PlayFabServerModels.GetUserAccountInfoResult>(
		cb => PlayFabServer.GetUserAccountInfo({ PlayFabId: player.id }, cb),
	);
	return {
		username: UserInfo?.Username,
		email: UserInfo?.PrivateInfo?.Email,
		providers: Auth.getProviders(UserInfo),
	};
};

const profileDeleteInner: InnerFunction<typeof API.profile.delete> = async (_body, _params, _notifier, player) => {
	//TODO: remove player from all rooms
	//TODO: remove player friendships edges
	await pfPromise<PlayFabAdminModels.DeletePlayerResult>(
		cb => PlayFabAdmin.DeletePlayer({ PlayFabId: player.id }, cb),
	);
};

registerEndpoint(API.profile.update, profileUpdateInner);
registerEndpoint(API.profile.addMethod, profileAddMethodInner);
registerEndpoint(API.profile.delete, profileDeleteInner);