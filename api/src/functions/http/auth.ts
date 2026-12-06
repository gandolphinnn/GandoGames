import { API } from '@gandogames/shared/dto';
import { Auth, InnerFunction, InnerPublicFunction, registerEndpoint, registerPublicEndpoint } from '../..';

const guestLoginInner: InnerPublicFunction<typeof API.auth.guestLogin> = async (body, notifier) => {
	notifier.errorCode = 401;
	notifier.errorMessage = 'Invalid custom ID';
	return await Auth.guestLogin(body.customId);
};

const loginInner: InnerPublicFunction<typeof API.auth.login> = async (body, notifier) => {
	notifier.errorCode = 401;
	notifier.errorMessage = 'Invalid email or password';
	return await Auth.login(body.email, body.password);
};

const googleLoginInner: InnerPublicFunction<typeof API.auth.googleLogin> = async (body, notifier) => {
	notifier.errorCode = 401;
	notifier.errorMessage = 'Invalid Google credential';
	if (typeof body?.idToken !== 'string' || !body.idToken.trim()) throw new Error('Missing Google credential');
	return Auth.googleLogin(body.idToken);
};

const registerInner: InnerPublicFunction<typeof API.auth.register> = async (body, notifier) => {
	notifier.errorCode = 400;
	notifier.errorMessage = 'Invalid registration data';
	return await Auth.register(body.email, body.password, body.username);
};

// The client already holds the ticket it authenticated with, so check returns just the player.
const checkInner: InnerFunction<typeof API.auth.check> = async (_body, _params, _notifier, player) => player;

registerPublicEndpoint(API.auth.guestLogin, guestLoginInner);
registerPublicEndpoint(API.auth.login, loginInner);
registerPublicEndpoint(API.auth.googleLogin, googleLoginInner);
registerPublicEndpoint(API.auth.register, registerInner);
registerEndpoint(API.auth.check, checkInner);