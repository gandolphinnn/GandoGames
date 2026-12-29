using Microsoft.Extensions.Configuration;
using PlayFab;
using PlayFab.AuthenticationModels;
using PlayFab.DataModels;

namespace Api.Common;

/// <summary>Title credentials for the Object API are separate from all player sessions.</summary>
public sealed class PlayerObjects(IConfiguration config)
{
	private readonly PlayFabApiSettings settings = new()
	{
		TitleId = config["PLAYFAB_TITLE_ID"],
		DeveloperSecretKey = config["PLAYFAB_SECRET_KEY"]
	};
	private readonly SemaphoreSlim gate = new(1, 1);
	private GetEntityTokenResponse? token;

	private async Task<string> TokenAsync(string? expired, CancellationToken ct)
	{
		await gate.WaitAsync(ct);
		try
		{
			if (token == null || token.EntityToken == expired || token.TokenExpiration <= DateTime.UtcNow.AddMinutes(1))
			{
				PlayFabAuthenticationInstanceAPI auth = new(settings, new());
				PlayFabResult<GetEntityTokenResponse> result = await auth.GetEntityTokenAsync(new()).WaitAsync(ct);
				if (result.Error != null) throw new InvalidOperationException($"PlayFab: {result.Error.Error}");
				token = result.Result;
			}
			return token.EntityToken;
		}
		finally { gate.Release(); }
	}

	private async Task<T> ExecuteAsync<T>(Func<PlayFabDataInstanceAPI, Task<PlayFabResult<T>>> operation, CancellationToken ct)
		where T : PlayFab.Internal.PlayFabResultCommon
	{
		string? expired = null;
		while (true)
		{
			string current = await TokenAsync(expired, ct);
			PlayFabAuthenticationContext context = new() { EntityToken = current };
			PlayFabResult<T> result = await operation(new(settings, context)).WaitAsync(ct);
			if (result.Error == null) return result.Result;
			if (expired != null || result.Error.Error is not (PlayFabErrorCode.EntityTokenInvalid or PlayFabErrorCode.EntityTokenExpired))
				throw new InvalidOperationException($"PlayFab: {result.Error.Error}");
			expired = current;
		}
	}

	internal async Task<string?> ReadAsync(string entityId, CancellationToken ct)
	{
		GetObjectsResponse result = await ExecuteAsync(client => client.GetObjectsAsync(new()
		{
			Entity = new() { Id = entityId, Type = "title_player_account" }, EscapeObject = true
		}), ct);
		return result.Objects?.GetValueOrDefault("mastermind")?.EscapedDataObject;
	}

	internal async Task SaveAsync(string entityId, string json, CancellationToken ct)
	{
		await ExecuteAsync(client => client.SetObjectsAsync(new()
		{
			Entity = new() { Id = entityId, Type = "title_player_account" },
			Objects = [new() { ObjectName = "mastermind", EscapedDataObject = json }]
		}), ct);
	}
}
