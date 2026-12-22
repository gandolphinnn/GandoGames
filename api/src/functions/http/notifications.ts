import { API, ErrorCode } from '@gandogames/shared/dto';
import { InnerFunction, InnerFunctionNotifier, registerEndpoint } from '../..';
import { Push } from '@gandogames/services';

const notificationsSubscribeInner: InnerFunction<typeof API.notifications.subscribe> = async (body, _, notifier, player) => {
	return await Push.subscribe(player.id, body);
};

const notificationsUnsubscribeInner: InnerFunction<typeof API.notifications.unsubscribe> = async (body, _, notifier, player) => {
	return await Push.unsubscribe(player.id, body?.endpoint);
};

registerEndpoint(API.notifications.subscribe, notificationsSubscribeInner);
registerEndpoint(API.notifications.unsubscribe, notificationsUnsubscribeInner);