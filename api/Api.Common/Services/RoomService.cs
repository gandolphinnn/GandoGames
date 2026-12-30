using System.Security.Cryptography;

namespace Api.Common;

public sealed class RoomService(PlayFabDbContext db, GameService games, IGameEvents events, ResourceLock locks)
{
	private static string GenerateRoomId() =>
		RandomNumberGenerator.GetString("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789", Limits.ROOM_ID_LENGTH);

	internal static GamePlayer PublicPlayer(GamePlayer player) => new()
	{
		Id = player.Id, EntityId = player.EntityId, Name = player.Name, Type = player.Type,
		Theme = player.Theme, Icon = player.Icon, Language = player.Language
	};

	private async Task<RoomData> SaveAsync(RoomData room, CancellationToken ct, string? join = null, string? leave = null)
	{
		room = await db.SaveRoomAsync(room, ct);
		if (join != null) await events.GroupAsync(room.Id, join, true, ct);
		if (leave != null) await events.GroupAsync(room.Id, leave, false, ct);
		await events.RoomAsync(room, ct);
		return room;
	}

	private async Task<RoomData> HostedAsync(string id, Player player, CancellationToken ct, bool waiting = true)
	{
		RoomData room = await db.RoomAsync(id, ct);
		if (room.HostId != player.Id) throw new ApiException(ErrorCode.NotRoomHost);
		if (waiting && room.Phase != GamePhase.Waiting) throw new ApiException(ErrorCode.GameStarted);
		return room;
	}

	public async Task<RoomData> CreateAsync(Player player, RoomCreateRequest body, CancellationToken ct)
	{
		if (GameOptions.GAMES_CONFIG[body.Game].Category != GameCategory.Room) throw new ApiException(ErrorCode.InvalidData);
		while (true)
		{
			string id = GenerateRoomId();
			await using IAsyncDisposable held = await locks.AcquireAsync(id, ct);
			if (await db.FindRoomAsync(id, ct) != null) continue;
			RoomData room = new(GamePhase.Waiting, [PublicPlayer(player)], id, player.Id, RoomAccessPolicy.Public,
				body.Game, [], [], DateTimeOffset.UtcNow);
			return await SaveAsync(room, ct, join: player.Id);
		}
	}

	internal static bool Visible(RoomData room, string id, DateTimeOffset now) =>
		room.Players.Any(p => p.Id == id) || room.Access == RoomAccessPolicy.Public && room.Phase == GamePhase.Waiting
			&& GameOptions.GAMES_CONFIG[room.GameId].Category == GameCategory.Room
			&& room.LastUpdate >= now.Subtract(GameOptions.RoomTimeFilter) && !room.KickedPlayers.Contains(id);

	private static RoomData View(RoomData room, string id) =>
		room.Players.Any(p => p.Id == id) ? room : room with { Chat = [], KickedPlayers = [] };

	public async Task<RoomData[]> ListAsync(Player player, CancellationToken ct)
	{
		DateTimeOffset now = DateTimeOffset.UtcNow;
		return (await db.RoomsAsync(ct)).Where(r => Visible(r, player.Id, now)).Select(r => View(r, player.Id)).ToArray();
	}

	public async Task<RoomData> GetAsync(Player player, string roomId, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await db.RoomAsync(roomId, ct);
		GamePlayer? current = Array.Find(room.Players, p => p.Id == player.Id);
		if (current == null && room.Access == RoomAccessPolicy.Closed) throw new ApiException(ErrorCode.RoomNotFound);
		if (current == null) return View(room, player.Id);
		if (current.Icon == player.Icon && current.Name == player.Name) return room;
		current.Icon = player.Icon;
		current.Name = player.Name;
		return await SaveAsync(room, ct);
	}

	public async Task<RoomData> JoinAsync(Player player, string roomId, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await db.RoomAsync(roomId, ct);
		if (room.Phase != GamePhase.Waiting) throw new ApiException(ErrorCode.GameStarted);
		if (room.Players.Any(p => p.Id == player.Id)) throw new ApiException(ErrorCode.AlreadyInRoom);
		if (room.Access == RoomAccessPolicy.Closed || room.KickedPlayers.Contains(player.Id))
			throw new ApiException(ErrorCode.RoomClosed);
		if (room.Players.Length >= GameOptions.GAMES_CONFIG[room.GameId].MaxPlayers)
			throw new ApiException(ErrorCode.MaxPlayersExceeded);
		return await SaveAsync(room with { Players = [.. room.Players, PublicPlayer(player)] }, ct, join: player.Id);
	}

	public async Task<Empty> LeaveAsync(Player player, string roomId, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await db.RoomAsync(roomId, ct);
		if (!room.Players.Any(p => p.Id == player.Id)) throw new ApiException(ErrorCode.NotInRoom);
		GamePlayer[] remaining = room.Players.Where(p => p.Id != player.Id).ToArray();
		GamePlayer? human = Array.Find(remaining, p => p.Type != PlayerType.Bot);
		if (human == null)
		{
			await CloseAsync(room, ct);
			return new();
		}
		room = room with { Players = remaining, HostId = room.HostId == player.Id ? human.Id : room.HostId };
		if (room.Phase == GamePhase.Playing)
		{
			if (remaining.Length < GameOptions.GAMES_CONFIG[room.GameId].MinPlayers)
				room = room with { Phase = GamePhase.Waiting };
			else await games.RemoveAsync(room, player.Id, ct);
		}
		await SaveAsync(room, ct, leave: player.Id);
		return new();
	}

	public async Task<RoomData> StartAsync(Player player, string roomId, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await HostedAsync(roomId, player, ct);
		GameConfig config = GameOptions.GAMES_CONFIG[room.GameId];
		if (room.Players.Length < config.MinPlayers) throw new ApiException(ErrorCode.NotEnoughPlayers);
		if (room.Players.Length > config.MaxPlayers) throw new ApiException(ErrorCode.MaxPlayersExceeded);
		return await games.StartAsync(room with { Phase = GamePhase.Playing }, ct);
	}

	public async Task<RoomData> SetAccessAsync(Player player, string roomId, RoomAccessSetRequest body, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await HostedAsync(roomId, player, ct);
		return await SaveAsync(room with { Access = body.Access }, ct);
	}

	public async Task<Empty> InviteAsync(Player player, string roomId, RoomInviteRequest body, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(body.FriendId)) throw new ApiException(ErrorCode.InvalidData);
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await HostedAsync(roomId, player, ct);
		if (room.Players.Length >= GameOptions.GAMES_CONFIG[room.GameId].MaxPlayers) throw new ApiException(ErrorCode.RoomFull);
		if (room.Players.Any(p => p.Id == body.FriendId)) throw new ApiException(ErrorCode.PlayerAlreadyInRoom);
		if (room.KickedPlayers.Contains(body.FriendId))
			room = await SaveAsync(room with { KickedPlayers = room.KickedPlayers.Where(id => id != body.FriendId).ToArray() }, ct);
		await events.InviteAsync(body.FriendId, room, ct);
		return new();
	}

	public async Task<RoomData> KickAsync(Player player, string roomId, string playerId, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await HostedAsync(roomId, player, ct);
		if (playerId == player.Id) throw new ApiException(ErrorCode.CannotKickSelf);
		GamePlayer target = Array.Find(room.Players, p => p.Id == playerId) ?? throw new ApiException(ErrorCode.PlayerNotFound);
		return await SaveAsync(room with
		{
			Players = room.Players.Where(p => p.Id != playerId).ToArray(),
			KickedPlayers = [.. room.KickedPlayers, playerId]
		}, ct, leave: target.Type == PlayerType.Bot ? null : playerId);
	}

	public async Task<Empty> AddBotAsync(Player player, string roomId, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await HostedAsync(roomId, player, ct);
		GameConfig config = GameOptions.GAMES_CONFIG[room.GameId];
		if (!config.SupportsBots) throw new ApiException(ErrorCode.BotsNotSupported);
		if (room.Players.Length >= config.MaxPlayers) throw new ApiException(ErrorCode.RoomFull);
		string id = GenerateRoomId();
		GamePlayer bot = new()
		{
			Id = id, EntityId = id, Name = $"Bot {room.Players.Count(p => p.Type == PlayerType.Bot) + 1}",
			Type = PlayerType.Bot, Icon = IconType.Bot, Theme = Theme.Light, Language = LangCode.En
		};
		await SaveAsync(room with { Players = [.. room.Players, bot] }, ct);
		return new();
	}

	private async Task CloseAsync(RoomData room, CancellationToken ct)
	{
		await db.DeleteRoomAsync(room.Id, ct);
		await Task.WhenAll(room.Players.Where(p => p.Type != PlayerType.Bot)
			.Select(p => events.GroupAsync(room.Id, p.Id, false, ct)));
		await events.DeletedAsync(room.Id, ct);
	}

	public async Task<Empty> DeleteAsync(Player player, string roomId, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		await CloseAsync(await HostedAsync(roomId, player, ct, false), ct);
		return new();
	}

	public async Task<Empty> SendAsync(Player player, string roomId, ChatSendRequest body, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(roomId, ct);
		RoomData room = await db.RoomAsync(roomId, ct);
		if (!room.Players.Any(p => p.Id == player.Id)) throw new ApiException(ErrorCode.NotInRoom);
		string text = body.Text?.Trim() ?? "";
		if (text.Length == 0) throw new ApiException(ErrorCode.MessageEmpty);
		if (text.Length > Limits.CHAT_MESSAGE_MAX_LENGTH) throw new ApiException(ErrorCode.MessageTooLong);
		ChatMessage message = new(player.Id, player.Name, text, DateTimeOffset.UtcNow);
		await db.SaveRoomAsync(room with { Chat = [.. room.Chat, message] }, ct);
		await events.ChatAsync(roomId, message, ct);
		return new();
	}

	public async Task<ModeratorRoomsListResponse> ListRoomsAsync(CancellationToken ct)
	{
		RoomData[] rooms = await db.RoomsAsync(ct);
		List<ModeratorGameState> states = [];
		foreach ((GameId id, GameConfig config) in GameOptions.GAMES_CONFIG)
			if (config.Category == GameCategory.Room) states.AddRange(await db.GamesAsync(id, ct));
		return new(rooms.Select(r => r with { Chat = [], KickedPlayers = [] }).ToArray(), states.ToArray());
	}

	public async Task<ModeratorRoomsListResponse> DeleteRoomAsync(string roomId, CancellationToken ct)
	{
		await using (await locks.AcquireAsync(roomId, ct))
			await CloseAsync(await db.RoomAsync(roomId, ct), ct);
		return await ListRoomsAsync(ct);
	}

	public async Task<ModeratorRoomsListResponse> DeleteGameAsync(string roomId, ModeratorGameDeleteRequest body, CancellationToken ct)
	{
		await using (await locks.AcquireAsync(roomId, ct))
			await db.DeleteGameAsync(roomId, body.GameId, ct);
		return await ListRoomsAsync(ct);
	}
}
