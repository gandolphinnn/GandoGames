import { HttpHandler, input, InvocationContext } from '@azure/functions';
import { API, ErrorCode } from '@gandogames/shared/dto';
import { Auth } from '@gandogames/services';
import { InnerFunctionNotifier, registerBaseEndpoint } from '../..';

const signalRInput = input.generic({
	type: 'signalRConnectionInfo',
	name: 'connectionInfo',
	hubName: 'gameHub',
	connectionStringSetting: 'AzureSignalRConnectionString',
	userId: '{query.userId}',
});

const negotiateHandler: HttpHandler = async (request, context: InvocationContext) => {
	try {
		const notifier = new InnerFunctionNotifier();
		notifier.errorCode = 401;
		notifier.errorMessage = ErrorCode.Unauthorized;
		const player = await Auth.authenticateSession(request, notifier);
		if (player.id !== request.query.get('userId')) {
			return { status: 401, jsonBody: { error: ErrorCode.Unauthorized } };
		}
		return { jsonBody: context.extraInputs.get(signalRInput) };
	} catch {
		return { status: 401, jsonBody: { error: ErrorCode.Unauthorized } };
	}
};

registerBaseEndpoint(API.signalr.negotiate, negotiateHandler, [signalRInput]);
