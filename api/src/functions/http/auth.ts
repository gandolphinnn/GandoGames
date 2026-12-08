import { API, RegisterRequest } from '@gandogames/shared/dto';
import { Auth, InnerFunction, InnerPublicFunction, registerEndpoint, registerPublicEndpoint } from '../..';

const guestLoginInner: InnerPublicFunction<typeof API.auth.guestLogin> = async (body, notifier) => {
	notifier.errorCode = 401;
	notifier.errorMessage = 'Invalid custom ID';
	return await Auth.guestLogin(body.customId);
};

const loginInner: InnerPublicFunction<typeof API.auth.login> = async (body, notifier) => {
	notifier.errorCode = 401;
	notifier.errorMessage = 'Invalid username or password';
	return await Auth.login(body.term, body.password);
};

const providerLoginInner: InnerPublicFunction<typeof API.auth.providerLogin> = async (body, notifier) => {
	notifier.errorCode = 401;
	notifier.errorMessage = 'Invalid Google credential';
	if (typeof body?.idToken !== 'string' || !body.idToken.trim()) throw new Error('Missing Google credential');
	return Auth.providerLogin(body.idToken, body.provider);
};

function validateCredentials(body: RegisterRequest): void {
	if (!/^[a-zA-Z0-9_-]{3,20}$/.test(body?.username ?? '') ||
		typeof body?.email !== 'string' || !body.email ||
		typeof body.password !== 'string' || body.password.length < 6) {
		throw new Error('Invalid credentials');
	}
}

const registerInner: InnerPublicFunction<typeof API.auth.register> = async (body, notifier) => {
	notifier.errorCode = 400;
	notifier.errorMessage = 'Invalid registration data';
	validateCredentials(body);
	return await Auth.register(body.username, body.email, body.password);
};

// The client already holds the ticket it authenticated with, so check returns just the player.
const checkInner: InnerFunction<typeof API.auth.check> = async (_body, _params, _notifier, player) => player;

registerPublicEndpoint(API.auth.guestLogin, guestLoginInner);
registerPublicEndpoint(API.auth.login, loginInner);
registerPublicEndpoint(API.auth.providerLogin, providerLoginInner);
registerPublicEndpoint(API.auth.register, registerInner);
registerEndpoint(API.auth.check, checkInner);