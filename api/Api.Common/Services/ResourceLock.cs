using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Specialized;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Api.Common;

/// <summary>Serialize PlayFab read-modify-write operations across Functions instances.</summary>
public sealed class ResourceLock(IConfiguration config, ILogger<ResourceLock> log)
{
	private readonly BlobContainerClient? container = string.IsNullOrWhiteSpace(config["AzureWebJobsStorage"])
		? null : new(config["AzureWebJobsStorage"], "room-locks");
	private readonly SemaphoreSlim[] local = Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
	private volatile bool initialized;

	public async Task<IAsyncDisposable> AcquireAsync(string key, CancellationToken ct)
	{
		if (container == null)
		{
			SemaphoreSlim gate = local[StringComparer.Ordinal.GetHashCode(key) & 255];
			await gate.WaitAsync(ct);
			return new LocalLock(gate);
		}
		if (!initialized)
		{
			await container.CreateIfNotExistsAsync(cancellationToken: ct);
			initialized = true;
		}

		BlobClient blob = container.GetBlobClient($"{key}.lock");
		BlobLeaseClient lease = blob.GetBlobLeaseClient();
		DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(10);
		while (true)
		{
			try
			{
				await lease.AcquireAsync(TimeSpan.FromSeconds(30), cancellationToken: ct);
				return new Lease(lease, log);
			}
			catch (RequestFailedException ex) when (ex.ErrorCode == "BlobNotFound" && DateTimeOffset.UtcNow < deadline)
			{
				try { await blob.UploadAsync(BinaryData.Empty, overwrite: false, cancellationToken: ct); }
				catch (RequestFailedException race) when (race.ErrorCode == "BlobAlreadyExists") { }
			}
			catch (RequestFailedException ex) when (ex.Status == 409 && DateTimeOffset.UtcNow < deadline)
			{
				await Task.Delay(100, ct);
			}
		}
	}

	private sealed class LocalLock(SemaphoreSlim gate) : IAsyncDisposable
	{
		public ValueTask DisposeAsync()
		{
			gate.Release();
			return ValueTask.CompletedTask;
		}
	}

	private sealed class Lease : IAsyncDisposable
	{
		private readonly BlobLeaseClient lease;
		private readonly ILogger log;
		private readonly CancellationTokenSource stop = new();
		private readonly Task renewal;

		public Lease(BlobLeaseClient lease, ILogger log)
		{
			this.lease = lease;
			this.log = log;
			renewal = RenewAsync();
		}

		private async Task RenewAsync()
		{
			using PeriodicTimer timer = new(TimeSpan.FromSeconds(10));
			try
			{
				while (await timer.WaitForNextTickAsync(stop.Token))
					await lease.RenewAsync(cancellationToken: stop.Token);
			}
			catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
			catch (RequestFailedException ex) { log.LogError(ex, "Failed to renew resource lease"); }
		}

		public async ValueTask DisposeAsync()
		{
			await stop.CancelAsync();
			await renewal;
			stop.Dispose();
			try { await lease.ReleaseAsync(); }
			catch (RequestFailedException ex) { log.LogWarning(ex, "Failed to release resource lease"); }
		}
	}
}
