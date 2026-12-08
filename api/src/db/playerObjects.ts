import { PlayFab } from 'playfab-sdk';

interface TitleToken { EntityToken: string; TokenExpiration: string }
interface PlayFabReply<T> { data?: T; error?: string; errorMessage?: string }

export class PlayerObjectsCtx {
	private static cached: Promise<TitleToken> | undefined;
	private constructor() {}

	public static async get(body: PlayFabDataModels.GetObjectsRequest): Promise<PlayFabDataModels.GetObjectsResponse> {
		return await this.playerObjects<PlayFabDataModels.GetObjectsResponse>('Object/GetObjects', body);
	}

	public static async set(body: PlayFabDataModels.SetObjectsRequest): Promise<PlayFabDataModels.SetObjectsResponse> {
		return await this.playerObjects<PlayFabDataModels.SetObjectsResponse>('Object/SetObjects', body);
	}

	public static async setLanguage(entityId: string, language: string): Promise<void> {
		await this.playerObjects('Profile/SetProfileLanguage', {
			Entity: { Id: entityId, Type: 'title_player_account' }, Language: language,
		});
	}

	// The Node SDK reads a process-wide entity token. Keep this credential scoped
	// to server-side Object API calls, including when multiple players share a worker.
	private static async playerObjects<T>(operation: string, body: unknown): Promise<T> {
		const token = await this.getTitleToken();
		const send = (value: TitleToken) => this.request<T>(operation, 'X-EntityToken', value.EntityToken, body);
		try { return await send(token); }
		catch (err) {
			const code = (err as { code?: string }).code;
			if (code !== 'EntityTokenInvalid' && code !== 'EntityTokenExpired') throw err;
			if (this.cached && (await this.cached) === token) this.cached = undefined;
			return send(await this.getTitleToken());
		}
	}

	private static async getTitleToken(): Promise<TitleToken> {
		if (this.cached) {
			const token = await this.cached;
			if (Date.parse(token.TokenExpiration) > Date.now() + 60_000) return token;
		}
		const pending = this.request<TitleToken>('Authentication/GetEntityToken', 'X-SecretKey', PlayFab.settings.developerSecretKey, {});
		this.cached = pending;
		try { return await pending; }
		catch (err) { if (this.cached === pending) this.cached = undefined; throw err; }
	}

	private static async request<T>(path: string, header: string, credential: string | undefined, body: unknown): Promise<T> {
		const title = PlayFab.settings.titleId;
		if (!title || !credential) throw new Error('Missing PlayFab server configuration');
		// The SDK exports these transport methods at runtime but omits their declarations.
		const sdk = PlayFab as typeof PlayFab & {
			GetServerUrl(): string;
			MakeRequest(url: string, request: unknown, authType: string, authValue: string,
				callback: (error: PlayFabReply<T> | null, result: PlayFabReply<T> | null) => void): void;
		};
		return new Promise<T>((resolve, reject) => {
			sdk.MakeRequest(sdk.GetServerUrl() + '/' + path, body, header, credential, (error, result) => {
				if (error || result?.data === undefined) {
					reject(Object.assign(new Error(error?.errorMessage || 'PlayFab request failed'), { code: error?.error }));
					return;
				}
				resolve(result.data);
			});
		});
	}
}
