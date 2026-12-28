using System.Text.Json;

namespace api;

public sealed class GameService(DbContext db, PlayerObjects objects, IGameEvents events, ResourceLock locks)
{
	private static string Key(Player player, GameRequest request)
	{
		if (GameOptions.GAMES_CONFIG[request.GameId].Category == GameCategory.Single)
		{
			if (request.RoomId != null) throw new ApiException(ErrorCode.InvalidData);
			return $"single/{player.EntityId}/mastermind";
		}
		if (string.IsNullOrWhiteSpace(request.RoomId)) throw new ApiException(ErrorCode.InvalidData);
		return request.RoomId;
	}

	private static IGameState NewGame(RoomData room) => room.GameId switch
	{
		GameId.Pankov => PankovGame.Start(room.Players),
		GameId.Poker => PokerGame.Start(room.Players),
		_ => throw new ApiException(ErrorCode.InvalidData)
	};

	internal static IGameState View(IGameState state, string id) => state switch
	{
		PokerGameState poker => PokerGame.View(poker, id),
		PankovGameState pankov => PankovGame.View(pankov, id),
		_ => throw new ApiException(ErrorCode.InvalidData)
	};

	private Task NotifyAsync(RoomData room, IGameState state, CancellationToken ct) =>
		Task.WhenAll(room.Players.Where(p => p.Type != PlayerType.Bot)
			.Select(p => events.StateAsync(p.Id, room.Id, View(state, p.Id), ct)));

	private async Task<RoomData> SaveAsync(RoomData room, IGameState state, CancellationToken ct)
	{
		await db.SaveGameAsync(room, state, ct);
		room = await db.SaveRoomAsync(room, ct);
		await NotifyAsync(room, state, ct);
		await events.RoomAsync(room, ct);
		return room;
	}

	internal Task<RoomData> StartAsync(RoomData room, CancellationToken ct) => SaveAsync(room, NewGame(room), ct);

	internal async Task RemoveAsync(RoomData room, string id, CancellationToken ct)
	{
		IGameState state = await db.GameAsync(room, ct) switch
		{
			PokerGameState poker => PokerGame.Remove(poker, id),
			PankovGameState pankov => PankovGame.Remove(pankov, id),
			_ => throw new ApiException(ErrorCode.GameNotFound)
		};
		await db.SaveGameAsync(room, state, ct);
		await NotifyAsync(room, state, ct);
	}

	private async Task<MastermindGameState> SingleAsync(Player player, GameActionRequest? action, bool reset, CancellationToken ct)
	{
		string? saved = reset ? null : await objects.ReadAsync(player.EntityId, ct);
		MastermindGame game = MastermindGame.Load(saved, player);
		if (action != null) game.Apply(action);
		if (saved == null || action != null || game.Restarted) await objects.SaveAsync(player.EntityId, game.Serialize(), ct);
		MastermindGameState state = game.View();
		if (reset || action != null) await events.StateAsync(player.Id, null, state, ct);
		return state;
	}

	public async Task<IGameState?> StateAsync(Player player, GameRequest body, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(Key(player, body), ct);
		if (body.RoomId == null) return await SingleAsync(player, null, false, ct);
		RoomData room = await db.RoomAsync(body.RoomId, ct);
		if (!room.Players.Any(p => p.Id == player.Id)) throw new ApiException(ErrorCode.NotInRoom);
		if (room.GameId != body.GameId) throw new ApiException(ErrorCode.GameNotFound);
		IGameState? state = await db.GameAsync(room, ct);
		return state == null ? null : View(state, player.Id);
	}

	public async Task<IGameState?> ActionAsync(Player player, GameActionRequest body, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(Key(player, body), ct);
		if (body.RoomId == null) return await SingleAsync(player, body, false, ct);
		RoomData room = await db.RoomAsync(body.RoomId, ct);
		if (room.Phase != GamePhase.Playing || room.GameId != body.GameId || !room.Players.Any(p => p.Id == player.Id))
			throw new ApiException(ErrorCode.NoActiveGame);
		JsonElement data = body.Data is JsonElement element ? element : JsonSerializer.SerializeToElement(body.Data);
		IGameState state = await db.GameAsync(room, ct) switch
		{
			PokerGameState poker => PokerGame.Apply(poker, player.Id, body.Action, data),
			PankovGameState pankov => PankovGame.Apply(pankov, player.Id, body.Action, data),
			_ => throw new ApiException(ErrorCode.GameNotFound)
		};
		await SaveAsync(room, state, ct);
		return View(state, player.Id);
	}

	public async Task<IGameState> ResetAsync(Player player, GameRequest body, CancellationToken ct)
	{
		await using IAsyncDisposable held = await locks.AcquireAsync(Key(player, body), ct);
		if (body.RoomId == null) return await SingleAsync(player, null, true, ct);
		RoomData room = await db.RoomAsync(body.RoomId, ct);
		if (room.HostId != player.Id || room.GameId != body.GameId) throw new ApiException(ErrorCode.NotRoomHost);
		IGameState state = NewGame(room);
		await SaveAsync(room with { Phase = GamePhase.Waiting }, state, ct);
		return View(state, player.Id);
	}
}
