export interface Environment {
	production: boolean;
	/** Public Meta App ID. Omit to hide Facebook sign-in. */
	facebookAppId?: string;
	/** Public web OAuth client ID for the Google OpenID connection in PlayFab. */
	googleClientId: string;
	/** Primary API origin, including the `/api` suffix. */
	apiBaseUrl: string;
	/** Optional API origin used when {@link apiBaseUrl} is unreachable. */
	apiFallbackUrl?: string;
}
