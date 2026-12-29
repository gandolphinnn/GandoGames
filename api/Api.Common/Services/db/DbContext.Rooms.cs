using System.Text.Json;
using PlayFab;
using PlayFab.ServerModels;

namespace Api.Common;

public sealed partial class DbContext
{
	private const string Rooms = "ROOMS_INDEX";
	private static readonly JsonSerializerOptions Json = CreateOptions();

	private static JsonSerializerOptions CreateOptions()
	{
		JsonSerializerOptions options = new();
		ContractJson.Configure(options);
		return options;
	}

	private static string Games(GameId game) => GameOptions.GAMES_CONFIG[game].Category == GameCategory.Room
		? $"{game.ToString().ToUpperInvariant()}_GAMES_INDEX" : throw new ApiException(ErrorCode.InvalidData);

	private async Task<Dictionary<string, SharedGroupDataRecord>> ReadAsync(string group, string? id, CancellationToken ct)
	{
		GetSharedGroupDataRequest request = new() { SharedGroupId = group, Keys = id == null ? null : [id] };
		PlayFabResult<GetSharedGroupDataResult> result = await Server.GetSharedGroupDataAsync(request).WaitAsync(ct);
		if (result.Error?.Error == PlayFabErrorCode.InvalidSharedGroupId)
		{
			// A concurrent first request can create the group between these two calls.
			await Server.CreateSharedGroupAsync(new() { SharedGroupId = group }).WaitAsync(ct);
			result = await Server.GetSharedGroupDataAsync(request).WaitAsync(ct);
		}
		Check(result.Error);
		return result.Result.Data ?? [];
	}

	private async Task WriteAsync(string group, string id, object? value, CancellationToken ct)
	{
		UpdateSharedGroupDataRequest request = new() { SharedGroupId = group };
		if (value == null) request.KeysToRemove = [id];
		else request.Data = new() { [id] = JsonSerializer.Serialize(value, Json) };
		PlayFabResult<UpdateSharedGroupDataResult> result = await Server.UpdateSharedGroupDataAsync(request).WaitAsync(ct);
		if (result.Error?.Error == PlayFabErrorCode.InvalidSharedGroupId)
		{
			await Server.CreateSharedGroupAsync(new() { SharedGroupId = group }).WaitAsync(ct);
			result = await Server.UpdateSharedGroupDataAsync(request).WaitAsync(ct);
		}
		Check(result.Error);
	}

	private static RoomData ParseRoom(string value)
	{
		RoomData room = JsonSerializer.Deserialize<RoomData>(value, Json) ?? throw new ApiException(ErrorCode.RoomNotFound);
		return room with { Chat = room.Chat ?? [], KickedPlayers = room.KickedPlayers ?? [] };
	}

	internal async Task<RoomData[]> RoomsAsync(CancellationToken ct) =>
		(await ReadAsync(Rooms, null, ct)).Values.Select(entry => ParseRoom(entry.Value)).ToArray();

	internal async Task<RoomData?> FindRoomAsync(string id, CancellationToken ct) =>
		(await ReadAsync(Rooms, id, ct)).TryGetValue(id, out SharedGroupDataRecord? entry) ? ParseRoom(entry.Value) : null;

	internal async Task<RoomData> RoomAsync(string id, CancellationToken ct) =>
		await FindRoomAsync(id, ct) ?? throw new ApiException(ErrorCode.RoomNotFound);

	internal async Task<RoomData> SaveRoomAsync(RoomData room, CancellationToken ct)
	{
		room = room with { LastUpdate = DateTimeOffset.UtcNow };
		await WriteAsync(Rooms, room.Id, room, ct);
		return room;
	}

	internal Task DeleteRoomAsync(string id, CancellationToken ct) => WriteAsync(Rooms, id, null, ct);

	internal async Task<IGameState?> GameAsync(RoomData room, CancellationToken ct)
	{
		string? value = (await ReadAsync(Games(room.GameId), room.Id, ct)).GetValueOrDefault(room.Id)?.Value;
		if (value == null) return null;
		return room.GameId switch
		{
			GameId.Poker => JsonSerializer.Deserialize<PokerGameState>(value, Json),
			GameId.Pankov => JsonSerializer.Deserialize<PankovGameState>(value, Json),
			_ => throw new ApiException(ErrorCode.InvalidData)
		};
	}

	internal Task SaveGameAsync(RoomData room, IGameState state, CancellationToken ct) =>
		WriteAsync(Games(room.GameId), room.Id, state, ct);

	internal Task DeleteGameAsync(string id, GameId game, CancellationToken ct) => WriteAsync(Games(game), id, null, ct);

	internal async Task<ModeratorGameState[]> GamesAsync(GameId game, CancellationToken ct)
	{
		Dictionary<string, SharedGroupDataRecord> entries = await ReadAsync(Games(game), null, ct);
		List<ModeratorGameState> result = [];
		foreach ((string id, SharedGroupDataRecord entry) in entries)
		{
			GameState<GamePlayer>? state = JsonSerializer.Deserialize<GameState<GamePlayer>>(entry.Value, Json);
			if (state != null) result.Add(new(state.Phase, state.Players, state.CurrentPlayerIndex, state.StartedAt,
				state.WinnerName, id, game));
		}
		return result.ToArray();
	}
}
