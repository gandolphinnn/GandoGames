import { API, ErrorCode, GandoError } from '@gandogames/shared/dto';
import { Auth } from '@gandogames/services';
import { InnerFunction, InnerPublicFunction, registerEndpoint, registerPublicEndpoint } from '../..';

const guestLoginInner: InnerPublicFunction<typeof API.auth.guestLogin> = async (body) => {
	return await Auth.guestLogin(body.customId);
};

const loginInner: InnerPublicFunction<typeof API.auth.login> = async (body) => {
	return await Auth.login(body.term, body.password);
};

const providerLoginInner: InnerPublicFunction<typeof API.auth.providerLogin> = async (body) => {
	if (body?.provider !== 'google' || typeof body.idToken !== 'string' || !body.idToken.trim()) {
		throw new GandoError(ErrorCode.InvalidProviderCredential, 400);
	}
	return body.register === true
		? Auth.providerRegister(body.idToken, body.provider)
		: Auth.providerLogin(body.idToken, body.provider);
};

const registerInner: InnerPublicFunction<typeof API.auth.register> = async (body) => {
	return await Auth.register(body.username, body.email, body.password);
};

// The client already holds the ticket it authenticated with, so check returns just the player.
const checkInner: InnerFunction<typeof API.auth.check> = async (_body, _params, _notifier, player) => player;

registerPublicEndpoint(API.auth.guestLogin, guestLoginInner);
registerPublicEndpoint(API.auth.login, loginInner);
registerPublicEndpoint(API.auth.providerLogin, providerLoginInner);
registerPublicEndpoint(API.auth.register, registerInner);
registerEndpoint(API.auth.check, checkInner);