using System.Text.Json;
using System.Text.Json.Nodes;
using PlayFab;
using PlayFab.ServerModels;

namespace Api.Common;

public sealed partial class PlayFabDbContext
{
	private const string Rooms = "ROOMS_INDEX";
	private static readonly JsonSerializerOptions Json = CreateOptions();

	private static JsonSerializerOptions CreateOptions()
	{
		JsonSerializerOptions options = new();
		ContractJson.Configure(options);
		return options;
	}

	private static string GamesIndex(GameId game)
	{
		if (GameOptions.GAMES_CONFIG[game].Category != GameCategory.Room)
			throw new ApiException(ErrorCode.InvalidData);
		return $"{game.ToString().ToUpperInvariant()}_GAMES_INDEX";
	}

	private async Task<Dictionary<string, SharedGroupDataRecord>> ReadAsync(string group, string? id, CancellationToken ct)
	{
		GetSharedGroupDataRequest request = new() { SharedGroupId = group, Keys = id == null ? null : [id] };
		PlayFabResult<GetSharedGroupDataResult> result = await Server.GetSharedGroupDataAsync(request).WaitAsync(ct);
		return ErrorCatcher(result).Data ?? [];
	}

	private async Task<UpdateSharedGroupDataResult> WriteAsync(string group, string id, object? value, CancellationToken ct)
	{
		UpdateSharedGroupDataRequest request = new() { SharedGroupId = group };
		if (value == null) request.KeysToRemove = [id];
		else request.Data = new() { [id] = JsonSerializer.Serialize(value, Json) };
		PlayFabResult<UpdateSharedGroupDataResult> result = await Server.UpdateSharedGroupDataAsync(request).WaitAsync(ct);
		return ErrorCatcher(result);
	}

	// Old Pankov saves can contain seats with an icon no longer in the contract.
	private static JsonNode? LegacyRoom(string value)
	{
		if (!value.Contains("\"bot\"", StringComparison.Ordinal)) return null;
		JsonNode? record = JsonNode.Parse(value);
		if (record?["players"] is not JsonArray players) return null;
		int count = players.Count;
		for (int i = count - 1; i >= 0; i--)
		{
			if ((string?)players[i]?["type"] == "bot" || (string?)players[i]?["icon"] == "bot")
				players.RemoveAt(i);
		}
		if (players.Count == count) return null;
		record["phase"] = "waiting";
		return record;
	}

	private static RoomData ParseRoom(string value)
	{
		RoomData room = LegacyRoom(value)?.Deserialize<RoomData>(Json)
			?? JsonSerializer.Deserialize<RoomData>(value, Json) ?? throw new ApiException(ErrorCode.RoomNotFound);
		return room with { Chat = room.Chat ?? [], KickedPlayers = room.KickedPlayers ?? [] };
	}

	internal async Task<RoomData[]> RoomsAsync(CancellationToken ct)
	{
		return (await ReadAsync(Rooms, null, ct)).Values.Select(entry => ParseRoom(entry.Value)).ToArray();
	}

	internal async Task<RoomData?> FindRoomAsync(string id, CancellationToken ct)
	{
		return (await ReadAsync(Rooms, id, ct)).TryGetValue(id, out SharedGroupDataRecord? entry) ? ParseRoom(entry.Value) : null;
	}

	internal async Task<RoomData> RoomAsync(string id, CancellationToken ct)
	{
		return await FindRoomAsync(id, ct) ?? throw new ApiException(ErrorCode.RoomNotFound);
	}

	internal async Task<RoomData> SaveRoomAsync(RoomData room, CancellationToken ct)
	{
		room = room with { LastUpdate = DateTimeOffset.UtcNow };
		await WriteAsync(Rooms, room.Id, room, ct);
		return room;
	}

	internal Task DeleteRoomAsync(string id, CancellationToken ct)
	{
		return WriteAsync(Rooms, id, null, ct);
	}

	internal async Task<IGameState?> GameAsync(RoomData room, CancellationToken ct)
	{
		string? value = (await ReadAsync(GamesIndex(room.GameId), room.Id, ct)).GetValueOrDefault(room.Id)?.Value;
		if (value == null || LegacyRoom(value) != null) return null;
		return room.GameId switch
		{
			GameId.Poker => JsonSerializer.Deserialize<PokerGameState>(value, Json),
			GameId.Pankov => JsonSerializer.Deserialize<PankovGameState>(value, Json),
			_ => throw new ApiException(ErrorCode.InvalidData)
		};
	}

	internal Task SaveGameAsync(RoomData room, IGameState state, CancellationToken ct)
	{
		return WriteAsync(GamesIndex(room.GameId), room.Id, state, ct);
	}

	internal Task DeleteGameAsync(string id, GameId game, CancellationToken ct)
	{
		return WriteAsync(GamesIndex(game), id, null, ct);
	}

	internal async Task<ModeratorGameState[]> GamesAsync(GameId game, CancellationToken ct)
	{
		Dictionary<string, SharedGroupDataRecord> entries = await ReadAsync(GamesIndex(game), null, ct);
		List<ModeratorGameState> result = [];
		foreach ((string id, SharedGroupDataRecord entry) in entries)
		{
			if (LegacyRoom(entry.Value) != null) continue;
			GameState<GamePlayer>? state = JsonSerializer.Deserialize<GameState<GamePlayer>>(entry.Value, Json);
			if (state != null) result.Add(new(state.Phase, state.Players, state.CurrentPlayerIndex, state.StartedAt,
				state.WinnerName, id, game));
		}
		return result.ToArray();
	}
}
