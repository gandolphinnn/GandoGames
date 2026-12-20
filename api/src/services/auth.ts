import { HttpRequest } from '@azure/functions';
import { readPush } from './push-store';
import { DEFAULT_PUSH_PREFERENCES, AuthResponse, IconType, LangCode, PASSWORD_MIN_LENGTH, PlayerRole, Player, ProviderId, Theme, USERNAME_REGEX, ErrorCode, GandoError, PlayerType, PlayerData } from '@gandogames/shared/dto';
import { PlayFabAdmin, PlayFabClient, PlayFabServer } from 'playfab-sdk';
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

	public static readonly DEF_DATA: Omit<PlayerData, 'name'> = {
		theme: 'dark',
		icon: 'profile',
		language: 'en',
		notifications: DEFAULT_PUSH_PREFERENCES,
	}

	/** Returns whether the user is registered or a guest based on their account information */
	public static isRegistered(info?: PlayFabServerModels.UserAccountInfo): boolean {
		return !!info?.PrivateInfo?.Email || !!info?.Username || !!info?.OpenIdInfo?.some(provider => provider.ConnectionId != undefined);
	}

	public static getProviders(info?: PlayFabServerModels.UserAccountInfo): ProviderId[] {
		return info?.OpenIdInfo?.some(provider => provider.ConnectionId === 'google') ? ['google'] : [];
	}

	public static async authenticateSession(request: HttpRequest, notifier: InnerFunctionNotifier): Promise<Player> {
		try {
			const header = request.headers.get('authorization');
			const sessionTicket = header?.startsWith('Bearer ') ? header.slice('Bearer '.length) : undefined
			if (!sessionTicket) throw new Error();
			const authResult = await pfPromise<PlayFabServerModels.AuthenticateSessionTicketResult>(
				cb => PlayFabServer.AuthenticateSessionTicket({ SessionTicket: sessionTicket }, cb),
			);
			
			const userInfo = authResult.UserInfo!;
			const id = userInfo!.PlayFabId!;
			const [profileResult, { preferences }] = await Promise.all([
				pfPromise<PlayFabServerModels.GetUserDataResult>(cb =>
					PlayFabServer.GetUserData({ PlayFabId: id, Keys: ['icon', 'theme', 'language', 'role'] }, cb)),
				readPush(id),
			]);
			const data = profileResult.Data;
			return {
				id: id,
				notifications: preferences,
				entityId: userInfo!.TitleInfo!.TitlePlayerAccount!.Id,
				username: userInfo!.Username,
				email: userInfo?.PrivateInfo?.Email,
				providers: this.getProviders(userInfo),
				type: this.isRegistered(userInfo) ? 'user' : 'guest',
				role: (data?.['role']?.Value as PlayerRole) ?? '',
				name: userInfo!.TitleInfo?.DisplayName!,
				icon: (data?.['icon']?.Value as IconType) ?? 'profile',
				theme: (data?.['theme']?.Value as Theme) ?? 'dark',
				language: (data?.['language']?.Value as LangCode) ?? 'en',
			};
		} catch (error) {
			throw new Error(ErrorCode.SessionExpired);
		}
	}

	public static async register(username: string, email: string, password: string): Promise<AuthResponse> {
		if (!USERNAME_REGEX.test(username)) throw new Error(ErrorCode.InvalidName);
		if (!email) throw new Error(ErrorCode.InvalidEmail);
		if (password.length < PASSWORD_MIN_LENGTH) throw new Error(ErrorCode.PasswordTooShort);

		try {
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
					...this.DEF_DATA,
				},
				sessionTicket: result.SessionTicket!,
			}
		} catch (err) {
			throw this.credentialErrorHandler(err);
		}
	}

	public static async guestLogin(customId: string): Promise<AuthResponse> {
		try {
			const result = await pfPromise<PlayFabClientModels.LoginResult>(
				cb => PlayFabClient.LoginWithCustomID({
					CustomId: customId,
					CreateAccount: true,
					InfoRequestParameters: this.INFO_REQUEST_PARAMS,
				}, cb),
			);
	
			if (result.NewlyCreated) {
				const displayName = await this.updateDisplayName(result.PlayFabId!, 'guest');
				result.InfoResultPayload!.PlayerProfile!.DisplayName = displayName;

				// Add the new guest player to the registry of guest players, so we can clean them up later if they don't convert to a registered account.
				try {
					const registryData = await pfPromise<PlayFabServerModels.GetTitleDataResult>(
						cb => PlayFabServer.GetTitleInternalData({ Keys: ['guest_player_ids'] }, cb),
					);
					const guestIds: string[] = JSON.parse(registryData.Data?.['guest_player_ids'] ?? '[]');
					guestIds.push(result.PlayFabId!);
					await pfPromise<PlayFabServerModels.SetTitleDataResult>(
						cb => PlayFabServer.SetTitleInternalData({ Key: 'guest_player_ids', Value: JSON.stringify(guestIds) }, cb),
					);
				} catch (err) {
					//? For now, don't block the guest login if the registry update fails.
					console.error('Error occurred while updating guest player registry:', err);
				}
			}
			return this.toAuthResponse(result);
		} catch (err) {
			throw new GandoError(ErrorCode.LoginFailed, 401, err);
		}
	}

	public static async login(term: string, password: string): Promise<AuthResponse> {
		try {
			const result = await pfPromise<PlayFabClientModels.LoginResult>(
				cb => term.includes('@')
					? PlayFabClient.LoginWithEmailAddress({ Email: term, Password: password, InfoRequestParameters: this.INFO_REQUEST_PARAMS }, cb)
					: PlayFabClient.LoginWithPlayFab({ Username: term, Password: password, InfoRequestParameters: this.INFO_REQUEST_PARAMS }, cb),
			);
			return this.toAuthResponse(result);
		} catch (err) {
			throw new GandoError(ErrorCode.InvalidCredentials, 401)
		}
	}

	public static async credentialsConnect(username: string, email: string, password: string) {
		try {
			await pfPromise<PlayFabClientModels.AddUsernamePasswordResult>(
				cb => PlayFabClient.AddUsernamePassword({
					Username: username,
					Email: email,
					Password: password,
				}, cb),
			);
		} catch (err) {
			throw this.credentialErrorHandler(err);
		}
	}

	public static async providerLogin(idToken: string, providerId: ProviderId): Promise<AuthResponse> {
		try {
			const result = await pfPromise<PlayFabClientModels.LoginResult>(
				cb => PlayFabClient.LoginWithOpenIdConnect({
					ConnectionId: providerId,
					IdToken: idToken,
					CreateAccount: false,
					InfoRequestParameters: this.INFO_REQUEST_PARAMS,
				}, cb),
			);
			return this.toAuthResponse(result);
		} catch (err) {
			throw new GandoError(ErrorCode.LoginFailed, 401);
		}
	}

	public static async providerRegister(idToken: string, providerId: ProviderId): Promise<AuthResponse> {
		try {
			const result = await pfPromise<PlayFabClientModels.LoginResult>(
				cb => PlayFabClient.LoginWithOpenIdConnect({
					ConnectionId: providerId,
					IdToken: idToken,
					CreateAccount: true,
					InfoRequestParameters: this.INFO_REQUEST_PARAMS,
				}, cb),
			);
			if (result.NewlyCreated) {
				const displayName = await this.updateDisplayName(result.PlayFabId!, 'user');
				result.InfoResultPayload!.PlayerProfile!.DisplayName = displayName;
			}
			return this.toAuthResponse(result);
		} catch (err) {
			throw new GandoError(ErrorCode.InvalidProviderCredential, 400, err);
		}
	}

	public static async providerConnect(idToken: string, providerId: ProviderId) {
		try {
			await pfPromise(
				cb => PlayFabClient.LinkOpenIdConnect({
					ConnectionId: providerId,
					IdToken: idToken,
					ForceLink: false,
				}, cb),
			);
		} catch (err) {
			throw new GandoError(ErrorCode.InvalidProviderCredential, 400, err);
		}
	}

	private static async toAuthResponse(result: PlayFabClientModels.LoginResult): Promise<AuthResponse> {
		const payload = result.InfoResultPayload;
		const info = payload?.AccountInfo;
		const userData = payload?.UserData;
		const { preferences } = await readPush(result.PlayFabId!);
		return {
			player: {
				id: result.PlayFabId!,
				entityId: result.EntityToken?.Entity!.Id!,
				notifications: preferences,
				username: info?.Username,
				email: info?.PrivateInfo?.Email,
				providers: this.getProviders(info),
				type: this.isRegistered(info) ? 'user' : 'guest',
				role: (userData?.['role']?.Value as PlayerRole) ?? '',
				name: payload?.PlayerProfile?.DisplayName!,
				theme: (userData?.['theme']?.Value as Theme) ?? this.DEF_DATA.theme,
				icon: (userData?.['icon']?.Value as IconType) ?? this.DEF_DATA.icon,
				language: (userData?.['language']?.Value as LangCode) ?? this.DEF_DATA.language,
			},
			sessionTicket: result.SessionTicket!,
		};
	}

	private static async updateDisplayName(playFabId: string, type: PlayerType) {
		let hash = 0;
		for (let i = 0; i < playFabId.length; i++) {
			hash = (hash * 31 + playFabId.charCodeAt(i)) % 1_000_000;
		}
		const displayName = type.toUpperCase() + String(hash).padStart(6, '0');
		try {
			await pfPromise(cb =>
				PlayFabAdmin.UpdateUserTitleDisplayName({ PlayFabId: playFabId!, DisplayName: displayName }, cb),
			);
		} catch (err) {
			console.error('DisplayName update failed', err);
		}
		return displayName;
	};

	private static credentialErrorHandler(err: unknown): GandoError {
		const pfErr = err as PlayFabModule.IPlayFabError;
		switch (pfErr.errorCode) {
			case 1005: case 1006:
				return new GandoError(ErrorCode.EmailTaken, 409, err);
			case 1007: case 1009:
				return new GandoError(ErrorCode.NameTaken, 409, err);
			case 1000:
				return new GandoError(ErrorCode.InvalidData, 400, err);
			default:
				return new GandoError(ErrorCode.InternalServerError, 500, err);
		}
	}
}
