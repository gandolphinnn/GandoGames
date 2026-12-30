using PlayFab;
using PlayFab.AuthenticationModels;
using PlayFab.DataModels;

namespace Api.Common;

/// <summary>Title credentials for the Object API are separate from all player sessions.</summary>
public sealed partial class PlayFabDbContext
{
	private readonly SemaphoreSlim Gate = new(1, 1);
	private GetEntityTokenResponse? Token;

	private async Task<string> TokenAsync(string? expired, CancellationToken ct)
	{
		await Gate.WaitAsync(ct);
		try
		{
			if (Token == null || Token.EntityToken == expired || Token.TokenExpiration <= DateTime.UtcNow.AddMinutes(1))
			{
				PlayFabAuthenticationInstanceAPI auth = new(ApiSettings, new());
				Token = ErrorCatcher(await auth.GetEntityTokenAsync(new()).WaitAsync(ct));
			}
			return Token.EntityToken;
		}
		finally { Gate.Release(); }
	}

	private async Task<T> ExecuteAsync<T>(Func<PlayFabDataInstanceAPI, Task<PlayFabResult<T>>> operation, CancellationToken ct)
		where T : PlayFab.Internal.PlayFabResultCommon
	{
		Task<PlayFabResult<T>> Send(string token)
		{
			PlayFabAuthenticationContext context = new() { EntityToken = token };
			return operation(new(ApiSettings, context));
		}

		string current = await TokenAsync(null, ct);
		PlayFabResult<T> result = await Send(current).WaitAsync(ct);
		try { return ErrorCatcher(result); }
		catch (InvalidOperationException) when (result.Error.Error is PlayFabErrorCode.EntityTokenInvalid or PlayFabErrorCode.EntityTokenExpired)
		{
			string refreshed = await TokenAsync(current, ct);
			return ErrorCatcher(await Send(refreshed).WaitAsync(ct));
		}
	}

	internal async Task<string?> ReadObjectAsync(string entityId, CancellationToken ct)
	{
		GetObjectsResponse result = await ExecuteAsync(client => client.GetObjectsAsync(new()
		{
			Entity = new() { Id = entityId, Type = "title_player_account" }, EscapeObject = true
		}), ct);
		return result.Objects?.GetValueOrDefault("mastermind")?.EscapedDataObject;
	}

	internal async Task SaveObjectAsync(string entityId, string json, CancellationToken ct)
	{
		await ExecuteAsync(client => client.SetObjectsAsync(new()
		{
			Entity = new() { Id = entityId, Type = "title_player_account" },
			Objects = [new() { ObjectName = "mastermind", EscapedDataObject = json }]
		}), ct);
	}
}
