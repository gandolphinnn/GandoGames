using Microsoft.AspNetCore.SignalR;
using Microsoft.Azure.SignalR.Management;
using Microsoft.Extensions.Configuration;

namespace api;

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
			manager ??= new ServiceManagerBuilder().WithOptions(o =>
				o.ConnectionString = config["AzureSignalRConnectionString"]
					?? throw new InvalidOperationException("Missing AzureSignalRConnectionString")).BuildServiceManager();
			return hub ??= await manager.CreateHubContextAsync("gameHub", ct);
		}
		finally { gate.Release(); }
	}

	public async ValueTask DisposeAsync()
	{
		if (hub != null) await hub.DisposeAsync();
		manager?.Dispose();
		gate.Dispose();
	}
}

public sealed class SignalRService(GameHub hub)
{
	public async Task NotifyAsync(string userId, string target, object?[] arguments, CancellationToken ct)
	{
		ServiceHubContext context = await hub.GetAsync(ct);
		await context.Clients.User(userId).SendCoreAsync(target, arguments, ct);
	}
}
