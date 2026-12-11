interface FacebookIdentity {
	init(options: { appId: string; version: string }): void;
	login(callback: (response: { authResponse?: { accessToken?: string } } | undefined) => void): void;
}

declare global {
	interface Window {
		FB?: FacebookIdentity;
	}
}

let pending: Promise<FacebookIdentity> | undefined;

export function loadFacebookIdentity(appId: string): Promise<FacebookIdentity> {
	return pending ??= new Promise<FacebookIdentity>((resolve, reject) => {
		const script = document.createElement('script');
		const initialize = () => {
			if (!window.FB) throw new Error('Facebook SDK unavailable');
			window.FB.init({ appId, version: 'v24.0' });
			resolve(window.FB);
		};
		const fail = () => {
			script.remove();
			reject(new Error('Facebook SDK unavailable'));
		};
		script.src = 'https://connect.facebook.net/en_US/sdk.js';
		script.async = true;
		script.onerror = fail;
		script.onload = () => {
			try { initialize(); }
			catch { fail(); }
		};
		if (window.FB) initialize();
		else document.head.append(script);
	}).catch(error => {
		pending = undefined;
		throw error;
	});
}
