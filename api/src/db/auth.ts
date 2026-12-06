import { HttpRequest } from '@azure/functions';
import { AuthResponse, GamePlayer, IconType, LangCode, PlayerRole, Theme } from '@gandogames/shared/dto';
import { PlayFabClient, PlayFabServer } from 'playfab-sdk';
import { InnerFunctionNotifier } from '../types';
import { pfPromise, PlayfabCtx } from '..';

const INFO_REQUEST_PARAMS: PlayFabClientModels.GetPlayerCombinedInfoRequestParams = {
	GetCharacterInventories: false,
	GetCharacterList: false,
	GetPlayerProfile: true,
	GetPlayerStatistics: false,
	GetTitleData: false,
	GetUserAccountInfo: true,
	GetUserData: true,
	UserDataKeys: ['icon', 'theme', 'language', 'role'],
	GetUserInventory: false,
	GetUserReadOnlyData: false,
	GetUserVirtualCurrency: false,
};


type LoginLike = {
	PlayFabId?: string;
	SessionTicket?: string;
	EntityToken?: PlayFabServerModels.EntityTokenResponse;
};

const generateGuestUsername = (customId: string): string => {
	let hash = 0;
	for (let i = 0; i < customId.length; i++) {
		hash = (hash * 31 + customId.charCodeAt(i)) % 1_000_000;
	}
	return `Guest${String(hash).padStart(6, '0')}`;
};

export class Auth {
	public static async authenticateSession(request: HttpRequest, notifier: InnerFunctionNotifier): Promise<GamePlayer> {
		const header = request.headers.get('authorization');
		const sessionTicket = header?.startsWith('Bearer ') ? header.slice('Bearer '.length) : undefined
		const { errorCode, errorMessage } = notifier;
		notifier.errorCode = 401;
		notifier.errorMessage = 'Session expired';
		if (!sessionTicket) throw new Error('Missing session ticket');
		const authResult = await pfPromise<PlayFabServerModels.AuthenticateSessionTicketResult>(
			cb => PlayFabServer.AuthenticateSessionTicket({ SessionTicket: sessionTicket }, cb),
		);
		notifier.errorCode = errorCode;
		notifier.errorMessage = errorMessage;
		const id = authResult.UserInfo!.PlayFabId!;
		const entity = authResult.UserInfo!.TitleInfo!.TitlePlayerAccount!.Id;
		const isGuest = !this.isRegistered(authResult.UserInfo);
		const name = authResult.UserInfo!.TitleInfo?.DisplayName || authResult.UserInfo!.Username || (isGuest ? 'Guest' : id);
		const profileResult = await pfPromise<PlayFabServerModels.GetUserDataResult>(
			cb => PlayFabServer.GetUserData({ PlayFabId: id, Keys: ['icon', 'theme', 'language', 'role'] }, cb),
		);
		const data = profileResult.Data;
		const player: GamePlayer = {
			id,
			name,
			entityId: entity,
			icon: (data?.['icon']?.Value as IconType) ?? 'profile',
			theme: (data?.['theme']?.Value as Theme) ?? 'dark',
			language: (data?.['language']?.Value as LangCode) ?? 'en',
			role: (data?.['role']?.Value as PlayerRole) ?? '',
			type: isGuest ? 'guest' : 'user',
		};
		return player;
	}

	public static async guestLogin(customId: string): Promise<AuthResponse> {
		const result = await pfPromise<PlayFabClientModels.LoginResult>(
			cb => PlayFabClient.LoginWithCustomID({
				CustomId: customId,
				CreateAccount: true,
				InfoRequestParameters: INFO_REQUEST_PARAMS,
			}, cb),
		);

		let name = result.InfoResultPayload?.PlayerProfile?.DisplayName;
		if (!name) {
			name = generateGuestUsername(customId);
			await pfPromise<PlayFabClientModels.UpdateUserTitleDisplayNameResult>(
				cb => PlayFabClient.UpdateUserTitleDisplayName({ DisplayName: name! }, cb),
			);
		}
		if (result.NewlyCreated) {
			const registryData = await pfPromise<PlayFabServerModels.GetTitleDataResult>(
				cb => PlayFabServer.GetTitleInternalData({ Keys: ['guest_player_ids'] }, cb),
			);
			const guestIds: string[] = JSON.parse(registryData.Data?.['guest_player_ids'] ?? '[]');
			guestIds.push(result.PlayFabId!);
			await pfPromise<PlayFabServerModels.SetTitleDataResult>(
				cb => PlayFabServer.SetTitleInternalData({ Key: 'guest_player_ids', Value: JSON.stringify(guestIds) }, cb),
			);
		}

		return this.toAuthResponse(result, name, true, result.InfoResultPayload?.UserData);
	}

	private static readonly googleConnection = 'google';

	public static isRegistered(info?: PlayFabServerModels.UserAccountInfo): boolean {
		return !!info?.Username || !!info?.OpenIdInfo?.some(provider => provider.ConnectionId === this.googleConnection);
	}

	public static async googleLogin(idToken: string): Promise<AuthResponse> {
		const result = await pfPromise<PlayFabClientModels.LoginResult>(
			cb => PlayFabClient.LoginWithOpenIdConnect({
				ConnectionId: this.googleConnection,
				IdToken: idToken,
				CreateAccount: true,
				InfoRequestParameters: INFO_REQUEST_PARAMS,
			}, cb),
		);
		const info = result.InfoResultPayload;
		return this.toAuthResponse(result, info?.PlayerProfile?.DisplayName || info?.AccountInfo?.Username, false, info?.UserData);
	}

	public static async login(email: string, password: string): Promise<AuthResponse> {
		const result = await pfPromise<PlayFabClientModels.LoginResult>(
			cb => PlayFabClient.LoginWithEmailAddress({ Email: email, Password: password, InfoRequestParameters: INFO_REQUEST_PARAMS }, cb),
		);
		return this.toAuthResponse(result, result.InfoResultPayload?.AccountInfo?.Username, false, result.InfoResultPayload?.UserData);
	}

	public static async register(email: string, password: string, username: string): Promise<AuthResponse> {
		const result = await pfPromise<PlayFabClientModels.RegisterPlayFabUserResult>(
			cb => PlayFabClient.RegisterPlayFabUser({
				Email: email,
				Password: password,
				Username: username,
				RequireBothUsernameAndEmail: true,
			}, cb),
		);
		return this.toAuthResponse(result, username, false);
	}

	private static toAuthResponse = (
		response: LoginLike,
		name: string | undefined,
		isGuest: boolean,
		userData?: Record<string, PlayFabClientModels.UserDataRecord>,
	): AuthResponse => ({
		player: {
			id: response.PlayFabId!,
			name: name || response.PlayFabId!,
			entityId: response.EntityToken?.Entity!.Id!,
			type: isGuest ? 'guest' : 'user',
			icon: (userData?.['icon']?.Value as IconType) ?? 'profile',
			theme: (userData?.['theme']?.Value as Theme) ?? 'dark',
			language: (userData?.['language']?.Value as LangCode) ?? 'en',
			role: (userData?.['role']?.Value as PlayerRole) ?? '',
		},
		sessionTicket: response.SessionTicket!,
	});
}
