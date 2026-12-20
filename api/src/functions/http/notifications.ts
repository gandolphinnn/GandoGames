import { API } from '@gandogames/shared/dto';
import { InnerFunction, registerEndpoint } from '../..';

const notificationsSubscribeInner: InnerFunction<typeof API.notifications.subscribe> = async (body, params, notifier, player) => {
};

const notificationsUnsubscribeInner: InnerFunction<typeof API.notifications.unsubscribe> = async (body, params, notifier, player) => {
};

registerEndpoint(API.notifications.subscribe, notificationsSubscribeInner);
registerEndpoint(API.notifications.unsubscribe, notificationsUnsubscribeInner);