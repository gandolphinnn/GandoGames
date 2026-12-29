using Azure.Core.Serialization;
using System.Text.Json;
using Microsoft.Azure.SignalR.Management;
using Microsoft.Extensions.Configuration;

namespace Api.Common;

public sealed class GameHub(IConfiguration config) : IAsyncDisposable
{
	private readonly SemaphoreSlim gate = new(1);
	private ServiceHubContext? hub;
	private ServiceManager? manager;

	public async Task<ServiceHubContext> GetAsync(CancellationToken ct)
	{
		await gate.WaitAsync(ct);
		try
		{
			manager ??= BuildManager();
			return hub ??= await manager.CreateHubContextAsync("gameHub", ct);
		}
		finally { gate.Release(); }
	}

	private ServiceManager BuildManager()
	{
		ServiceManagerBuilder builder = new();
		return builder.WithOptions(o =>
		{
			o.ConnectionString = config["AzureSignalRConnectionString"]
				?? throw new InvalidOperationException("Missing AzureSignalRConnectionString");
			JsonSerializerOptions json = new();
			ContractJson.Configure(json);
			JsonObjectSerializer serializer = new(json);
			o.UseJsonObjectSerializer(serializer);
		}).BuildServiceManager();
	}

	public async ValueTask DisposeAsync()
	{
		if (hub != null) await hub.DisposeAsync();
		manager?.Dispose();
		gate.Dispose();
	}
}

public sealed class SignalRService(GameHub hub) : IGameEvents
{
	public async Task<NegotiateResponse> NegotiateAsync(string id, string? requestedId, CancellationToken ct)
	{
		if (id != requestedId) throw new ApiException(ErrorCode.Unauthorized);
		ServiceHubContext context = await hub.GetAsync(ct);
		Microsoft.AspNetCore.Http.Connections.NegotiationResponse response =
			await context.NegotiateAsync(new() { UserId = id }, ct);
		if (response.Url == null || response.AccessToken == null) throw new ApiException(ErrorCode.InternalServerError);
		return new(response.Url, response.AccessToken);
	}

	public async Task GroupAsync(string roomId, string userId, bool join, CancellationToken ct)
	{
		ServiceHubContext context = await hub.GetAsync(ct);
		if (join) await context.UserGroups.AddToGroupAsync(userId, $"room-{roomId}", ct);
		else await context.UserGroups.RemoveFromGroupAsync(userId, $"room-{roomId}", ct);
	}

	public async Task RoomAsync(RoomData room, CancellationToken ct)
	{
		ServiceHubContext context = await hub.GetAsync(ct);
		await context.Clients.All.SendCoreAsync(Target(nameof(ISignalREvents.RoomUpsert)), [room with { Chat = [] }], ct);
	}

	public async Task DeletedAsync(string id, CancellationToken ct)
	{
		ServiceHubContext context = await hub.GetAsync(ct);
		await context.Clients.All.SendCoreAsync(Target(nameof(ISignalREvents.RoomDeleted)), [id], ct);
	}

	public async Task ChatAsync(string roomId, ChatMessage message, CancellationToken ct)
	{
		ServiceHubContext context = await hub.GetAsync(ct);
		await context.Clients.Group($"room-{roomId}").SendCoreAsync(Target(nameof(ISignalREvents.ChatMessage)), [roomId, message], ct);
	}

	public Task InviteAsync(string id, RoomData room, CancellationToken ct) =>
		NotifyAsync(id, Target(nameof(ISignalREvents.RoomInvite)), [room.Id, room.GameId], ct);

	public Task RequestAsync(string id, Friend from, CancellationToken ct) =>
		NotifyAsync(id, Target(nameof(ISignalREvents.FriendRequest)), [from], ct);

	public Task FriendsChangedAsync(string id, CancellationToken ct) =>
		NotifyAsync(id, Target(nameof(ISignalREvents.FriendsChanged)), [], ct);

	public Task StateAsync(string id, string? roomId, IGameState state, CancellationToken ct) =>
		NotifyAsync(id, Target(nameof(ISignalREvents.GameStateUpdated)), [roomId, state], ct);

	private static string Target(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);

	public async Task NotifyAsync(string userId, string target, object?[] arguments, CancellationToken ct)
	{
		ServiceHubContext context = await hub.GetAsync(ct);
		await context.Clients.User(userId).SendCoreAsync(target, arguments, ct);
	}
}
