import { API } from '@gandogames/shared/dto';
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
	notifier.errorMessage = 'Invalid provider credential';
	if (body?.provider !== 'google' || typeof body.idToken !== 'string' || !body.idToken.trim()) {
		throw new Error('Invalid provider credential');
	}
	return body.register === true
		? Auth.providerRegister(body.idToken, body.provider)
		: Auth.providerLogin(body.idToken, body.provider);
};

const registerInner: InnerPublicFunction<typeof API.auth.register> = async (body, notifier) => {
	notifier.errorCode = 400;
	notifier.errorMessage = 'Invalid registration data';
	return await Auth.register(body.username, body.email, body.password);
};

// The client already holds the ticket it authenticated with, so check returns just the player.
const checkInner: InnerFunction<typeof API.auth.check> = async (_body, _params, _notifier, player) => player;

registerPublicEndpoint(API.auth.guestLogin, guestLoginInner);
registerPublicEndpoint(API.auth.login, loginInner);
registerPublicEndpoint(API.auth.providerLogin, providerLoginInner);
registerPublicEndpoint(API.auth.register, registerInner);
registerEndpoint(API.auth.check, checkInner);