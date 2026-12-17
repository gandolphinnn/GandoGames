interface GoogleIdentity {
	initialize(options: { client_id: string; nonce: string; callback: (response: { credential: string }) => void }): void;
	renderButton(element: HTMLElement, options: { theme: string; size: string; width: number; locale: string; text: 'signin_with' | 'signup_with'; click_listener: () => void }): void;
}

declare global {
	interface Window {
		google?: { accounts?: { id?: GoogleIdentity } };
	}
}

let pending: Promise<GoogleIdentity> | undefined;

export function loadGoogleIdentity(): Promise<GoogleIdentity> {
	const identity = window.google?.accounts?.id;
	if (identity) return Promise.resolve(identity);
	return pending ??= new Promise<GoogleIdentity>((resolve, reject) => {
		const script = document.createElement('script');
		script.src = 'https://accounts.google.com/gsi/client';
		script.async = true;
		const failed = () => {
			script.remove();
			pending = undefined;
			reject(new Error('Google Identity Services unavailable'));
		};
		script.onerror = failed;
		script.onload = () => {
			const loaded = window.google?.accounts?.id;
			if (loaded) resolve(loaded);
			else failed();
		};
		document.head.append(script);
	});
}
