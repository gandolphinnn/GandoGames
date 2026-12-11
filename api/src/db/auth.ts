import { HttpRequest } from '@azure/functions';
import { AuthResponse, IconType, LangCode, PlayerRole, Player, ProviderId, RegisterRequest, Theme, USERNAME_REGEX } from '@gandogames/shared/dto';
import { PlayFabClient, PlayFabServer } from 'playfab-sdk';
import { InnerFunctionNotifier } from '../types';
import { pfPromise } from '..';

export class Auth {
	public static readonly INFO_REQUEST_PARAMS: PlayFabClientModels.GetPlayerCombinedInfoRequestParams = {
		GetCharacterInventories: false,
		GetCharacterList: false,
		GetPlayerProfile: true,
		GetPlayerStatistics: false,
		GetTitleData: false,
		GetUserAccountInfo: true,
		GetUserData: true,
		GetUserInventory: false,
		GetUserReadOnlyData: false,
		GetUserVirtualCurrency: false,
	};

	/** Returns whether the user is registered or a guest based on their account information */
	public static isRegistered(info?: PlayFabServerModels.UserAccountInfo): boolean {
		return !!info?.PrivateInfo?.Email || !!info?.Username || !!info?.OpenIdInfo?.some(provider => provider.ConnectionId != undefined);
	}

	public static async authenticateSession(request: HttpRequest, notifier: InnerFunctionNotifier): Promise<Player> {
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

		const userInfo = authResult.UserInfo!;
		const id = userInfo!.PlayFabId!;
		const profileResult = await pfPromise<PlayFabServerModels.GetUserDataResult>(
			cb => PlayFabServer.GetUserData({ PlayFabId: id, Keys: ['icon', 'theme', 'language', 'role'] }, cb),
		);
		const data = profileResult.Data;
		return {
			id: id,
			entityId: userInfo!.TitleInfo!.TitlePlayerAccount!.Id,
			username: userInfo!.Username,
			email: userInfo?.PrivateInfo?.Email,
			providers: userInfo?.OpenIdInfo?.map(provider => provider.Issuer as ProviderId),
			type: this.isRegistered(userInfo) ? 'user' : 'guest',
			role: (data?.['role']?.Value as PlayerRole) ?? '',
			name: userInfo!.TitleInfo?.DisplayName!,
			icon: (data?.['icon']?.Value as IconType) ?? 'profile',
			theme: (data?.['theme']?.Value as Theme) ?? 'dark',
			language: (data?.['language']?.Value as LangCode) ?? 'en',
		};
	}

	public static async register(username: string, email: string, password: string): Promise<AuthResponse> {
		if (!USERNAME_REGEX.test(username)) throw new Error('Invalid username');
		if (!email) throw new Error('Invalid email');
		if (password.length < 6) throw new Error('Password must be at least 6 characters long');

		const result = await pfPromise<PlayFabClientModels.RegisterPlayFabUserResult>(
			cb => PlayFabClient.RegisterPlayFabUser({
				Username: username,
				Email: email,
				Password: password,
				DisplayName: username,
				RequireBothUsernameAndEmail: true,
			}, cb),
		);
		return {
			player: {
				id: result.PlayFabId!,
				entityId: result.EntityToken?.Entity!.Id!,
				username: username,
				email,
				providers: [],
				type: 'user',
				role: '',
				name: username,
				theme: 'dark',
				icon: 'profile',
				language: 'en',
			},
			sessionTicket: result.SessionTicket!,
		}
	}

	public static async guestLogin(customId: string): Promise<AuthResponse> {
		const result = await pfPromise<PlayFabClientModels.LoginResult>(
			cb => PlayFabClient.LoginWithCustomID({
				CustomId: customId,
				CreateAccount: true,
				InfoRequestParameters: this.INFO_REQUEST_PARAMS,
			}, cb),
		);

		if (result.NewlyCreated) {
			// Add the new guest player to the registry of guest players, so we can clean them up later if they don't convert to a registered account.
			const registryData = await pfPromise<PlayFabServerModels.GetTitleDataResult>(
				cb => PlayFabServer.GetTitleInternalData({ Keys: ['guest_player_ids'] }, cb),
			);
			const guestIds: string[] = JSON.parse(registryData.Data?.['guest_player_ids'] ?? '[]');
			guestIds.push(result.PlayFabId!);
			await pfPromise<PlayFabServerModels.SetTitleDataResult>(
				cb => PlayFabServer.SetTitleInternalData({ Key: 'guest_player_ids', Value: JSON.stringify(guestIds) }, cb),
			);
		}
		return this.toAuthResponse(result);
	}

	public static async login(term: string, password: string): Promise<AuthResponse> {
		const result = await pfPromise<PlayFabClientModels.LoginResult>(
			cb => term.includes('@')
				? PlayFabClient.LoginWithEmailAddress({ Email: term, Password: password, InfoRequestParameters: this.INFO_REQUEST_PARAMS }, cb)
				: PlayFabClient.LoginWithPlayFab({ Username: term, Password: password, InfoRequestParameters: this.INFO_REQUEST_PARAMS }, cb),
		);
		return this.toAuthResponse(result);
	}

	public static async providerLogin(idToken: string, providerId: ProviderId): Promise<AuthResponse> {
		const result = await pfPromise<PlayFabClientModels.LoginResult>(
			cb => PlayFabClient.LoginWithOpenIdConnect({
				ConnectionId: providerId,
				IdToken: idToken,
				CreateAccount: false,
				InfoRequestParameters: this.INFO_REQUEST_PARAMS,
			}, cb),
		);
		return this.toAuthResponse(result);
	}

	public static async providerRegister(idToken: string, providerId: ProviderId): Promise<AuthResponse> {
		const result = await pfPromise<PlayFabClientModels.LoginResult>(
			cb => PlayFabClient.LoginWithOpenIdConnect({
				ConnectionId: providerId,
				IdToken: idToken,
				CreateAccount: true,
				InfoRequestParameters: this.INFO_REQUEST_PARAMS,
			}, cb),
		);
		return this.toAuthResponse(result);
	}

	private static toAuthResponse(result: PlayFabClientModels.LoginResult): AuthResponse {
		const payload = result.InfoResultPayload;
		const info = payload?.AccountInfo;
		const userData = payload?.UserData;
		return {
			player: {
				id: result.PlayFabId!,
				entityId: result.EntityToken?.Entity!.Id!,
				username: info?.Username,
				email: info?.PrivateInfo?.Email,
				providers: info?.OpenIdInfo?.map(provider => provider.Issuer as ProviderId),
				type: this.isRegistered(info) ? 'user' : 'guest',
				role: (userData?.['role']?.Value as PlayerRole) ?? '',
				name: payload?.PlayerProfile?.DisplayName!,
				theme: (userData?.['theme']?.Value as Theme) ?? 'dark',
				icon: (userData?.['icon']?.Value as IconType) ?? 'profile',
				language: (userData?.['language']?.Value as LangCode) ?? 'en',
			},
			sessionTicket: result.SessionTicket!,
		};
	}
}
