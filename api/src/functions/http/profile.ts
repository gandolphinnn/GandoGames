import { PlayFabAdmin, PlayFabServer } from 'playfab-sdk';
import { API, IconType, LANGUAGES, PLAYER_ICONS, LangCode, ProfileData, Theme } from '@gandogames/shared/dto';
import { InnerFunction, pfPromise, registerEndpoint } from '../..';

import { PlayerObjectsCtx } from '../../db/playerObjects';

const DEFAULT_PROFILE_DATA: ProfileData = {
	theme: 'light',
	icon: 'profile',
	language: 'en',
};

async function readProfile(id: string): Promise<ProfileData> {
	const result = await pfPromise<PlayFabServerModels.GetUserDataResult>(
		cb => PlayFabServer.GetUserData({ PlayFabId: id, Keys: ['icon', 'theme', 'language'] }, cb),
	);

	return {
		icon: result.Data?.['icon']?.Value as IconType ?? DEFAULT_PROFILE_DATA.icon,
		theme: result.Data?.['theme']?.Value as Theme ?? DEFAULT_PROFILE_DATA.theme,
		language: result.Data?.['language']?.Value as LangCode ?? DEFAULT_PROFILE_DATA.language,
	};
}

const profileGetInner: InnerFunction<typeof API.profile.get> = async (_body, _params, _notifier, player) => {
	return readProfile(player.id);
};

const profileUpdateInner: InnerFunction<typeof API.profile.update> = async (body, _params, notifier, player) => {
	const data: Record<string, string> = {};
	if (body.icon && !PLAYER_ICONS.some(icon => icon.id === body.icon && !icon.reserved)) throw new Error('Invalid icon');
	if (body.language && !LANGUAGES.some(language => language.value === body.language)) throw new Error('Invalid language');
	const displayName = body.displayName?.trim();
	if (body.displayName !== undefined && (!displayName || displayName.length < 3 || displayName.length > 25)) {
		notifier.errorCode = 400;
		throw new Error('Display name must be 3–25 characters');
	}
	if (body.icon) {
		const url = new URL('/icons/players/' + body.icon + '.svg', process.env['SITE_ORIGIN'] || 'https://www.gandogames.org');
		await pfPromise(cb => PlayFabServer.UpdateAvatarUrl({ PlayFabId: player.id, ImageUrl: url.href }, cb));
		data['icon'] = body.icon;
	}
	if (body.language) await PlayerObjectsCtx.setLanguage(player.entityId, body.language);
	if (body.theme) data['theme'] = body.theme;
	if (body.language) data['language'] = body.language;

	if (Object.keys(data).length > 0) {
		await pfPromise<PlayFabServerModels.UpdateUserDataResult>(
			cb => PlayFabServer.UpdateUserData({ PlayFabId: player.id, Data: data }, cb),
		);
	}
	if (displayName && (player.needsDisplayName || displayName !== player.name)) {
		await pfPromise(cb => PlayFabAdmin.UpdateUserTitleDisplayName({ PlayFabId: player.id, DisplayName: displayName }, cb));
	}
	return readProfile(player.id);
};

const profileDeleteInner: InnerFunction<typeof API.profile.delete> = async (_body, _params, _notifier, player) => {
	await pfPromise<PlayFabAdminModels.DeletePlayerResult>(
		cb => PlayFabAdmin.DeletePlayer({ PlayFabId: player.id }, cb),
	);
};

registerEndpoint(API.profile.get, profileGetInner);
registerEndpoint(API.profile.update, profileUpdateInner);
registerEndpoint(API.profile.delete, profileDeleteInner);
