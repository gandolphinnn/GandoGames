import { API, CHAT_MESSAGE_MAX_LENGTH, ChatMessage, ErrorCode } from '@gandogames/shared/dto';
import { PlayfabCtx } from '@gandogames/services';
import { InnerFunction, registerEndpoint } from '../..';

const chatSendInner: InnerFunction<typeof API.chat.send> = async (body, params, notifier, player) => {
	const room = await PlayfabCtx.rooms.get(params.roomId);
	if (room == null) throw new Error(ErrorCode.RoomNotFound);
	if (!room.players.some(p => p.id === player.id)) throw new Error(ErrorCode.NotInRoom);

	const text = body.text?.trim() ?? '';
	if (!text) throw new Error(ErrorCode.MessageEmpty);
	if (text.length > CHAT_MESSAGE_MAX_LENGTH) throw new Error(ErrorCode.MessageTooLong);

	const message: ChatMessage = {
		playerId: player.id,
		playerName: player.name,
		text,
		timestamp: new Date(),
	};

	room.chat = [...(room.chat ?? []), message];
	await PlayfabCtx.rooms.upsert(params.roomId, room);
	notifier.chatMessage(params.roomId, message);
};

registerEndpoint(API.chat.send, chatSendInner);
