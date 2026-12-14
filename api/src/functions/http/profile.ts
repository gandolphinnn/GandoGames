import { PlayFabAdmin, PlayFabClient, PlayFabServer } from 'playfab-sdk';
import { API, IconType, LANGUAGES, PLAYER_ICONS, LangCode, PlayerData, Theme, USERNAME_REGEX, ProviderId, ErrorCode } from '@gandogames/shared/dto';
import { Auth, InnerFunction, pfPromise, registerEndpoint } from '../..';

const DEFAULT_PROFILE_DATA: Omit<PlayerData, 'name'> = {
	theme: 'light',
	icon: 'profile',
	language: 'en',
};

const profileUpdateInner: InnerFunction<typeof API.profile.update> = async (body, _params, notifier, player) => {
	const data: Record<string, string> = {};
	if (body.icon && !PLAYER_ICONS.some(icon => icon.id === body.icon && !icon.reserved)) throw new Error(ErrorCode.InvalidIcon);
	if (body.language && !LANGUAGES.some(language => language.value === body.language)) throw new Error(ErrorCode.InvalidLanguage);
	const name = body.name?.trim();
	if (!name || !USERNAME_REGEX.test(name)) {
		notifier.errorCode = 400;
		throw new Error(ErrorCode.InvalidName);
	}
	if (body.theme) data['theme'] = body.theme;
	if (body.icon) data['icon'] = body.icon;
	if (body.language) data['language'] = body.language;

	if (Object.keys(data).length > 0) {
		await pfPromise<PlayFabServerModels.UpdateUserDataResult>(
			cb => PlayFabServer.UpdateUserData({ PlayFabId: player.id, Data: data }, cb),
		);
	}
	if (name && name !== player.name) {
		await pfPromise(cb => PlayFabAdmin.UpdateUserTitleDisplayName({ PlayFabId: player.id, DisplayName: name }, cb));
	}

	const fullResult = await pfPromise<PlayFabServerModels.GetPlayerCombinedInfoResult>(
		cb => PlayFabServer.GetPlayerCombinedInfo({
			PlayFabId: player.id,
			InfoRequestParameters: Auth.INFO_REQUEST_PARAMS,
		}, cb),
	);
	const result = fullResult.InfoResultPayload!;
	return {
		name: result.PlayerProfile?.DisplayName ?? player.name,
		theme: result.UserData?.['theme']?.Value as Theme ?? DEFAULT_PROFILE_DATA.theme,
		icon: result.UserData?.['icon']?.Value as IconType ?? DEFAULT_PROFILE_DATA.icon,
		language: result.UserData?.['language']?.Value as LangCode ?? DEFAULT_PROFILE_DATA.language,
	};
};

const profileAddMethodInner: InnerFunction<typeof API.profile.addMethod> = async (body, _params, _notifier, player) => {
	if (body.provider == 'credentials') {
		await pfPromise(
			cb => PlayFabClient.AddUsernamePassword({ Email: body.email, Username: body.username, Password: body.password }, cb),
		);
	}
	else {
		await pfPromise(
			cb => PlayFabClient.LinkOpenIdConnect({ ConnectionId: body.provider, IdToken: body.idToken }, cb),
		);
	}
	const result = await pfPromise<PlayFabClientModels.GetAccountInfoResult>(
		cb => PlayFabClient.GetAccountInfo({ PlayFabId: player.id }, cb),
	);
	const username = result.AccountInfo?.Username;
	const email = result.AccountInfo?.PrivateInfo?.Email;
	const providers = result.AccountInfo?.OpenIdInfo?.map(a => a.Issuer as ProviderId) ?? [];
	return { username, email, providers };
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
