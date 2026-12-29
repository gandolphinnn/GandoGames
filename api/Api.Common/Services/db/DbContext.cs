using Microsoft.Extensions.Configuration;
using PlayFab;
using PlayFab.ServerModels;

namespace Api.Common;

public sealed partial class DbContext(IConfiguration config)
{
	private PlayFabServerInstanceAPI? server;
	private PlayFabServerInstanceAPI Server => server ??= new(new PlayFabApiSettings
	{
		TitleId = Required("PLAYFAB_TITLE_ID"),
		DeveloperSecretKey = Required("PLAYFAB_SECRET_KEY")
	});

	private string Required(string key) => !string.IsNullOrWhiteSpace(config[key])
		? config[key]! : throw new InvalidOperationException($"Missing {key}");

	public async Task<UserAccountInfo?> AuthenticateAsync(string ticket, CancellationToken ct)
	{
		PlayFabResult<AuthenticateSessionTicketResult> result = await Server.AuthenticateSessionTicketAsync(new() { SessionTicket = ticket }).WaitAsync(ct);
		if (result.Error?.Error is PlayFabErrorCode.InvalidSessionTicket or PlayFabErrorCode.InvalidTicket
			or PlayFabErrorCode.NotAuthenticated or PlayFabErrorCode.InvalidParams)
			return null;
		Check(result.Error);
		if (result.Result.IsSessionTicketExpired == true) return null;
		session.ClientSessionTicket = ticket;
		return result.Result.UserInfo;
	}

	public async Task<Dictionary<string, UserDataRecord>> ProfileAsync(string id, CancellationToken ct)
	{
		PlayFabResult<GetUserDataResult> result = await Server.GetUserDataAsync(new()
		{
			PlayFabId = id, Keys = ["icon", "theme", "language"]
		}).WaitAsync(ct);
		Check(result.Error);
		return result.Result.Data ?? [];
	}

	public async Task<PlayerRole> RoleAsync(string id, CancellationToken ct)
	{
		// Never grant permissions from client-writable UserData.
		PlayFabResult<GetUserDataResult> result = await Server.GetUserReadOnlyDataAsync(new() { PlayFabId = id, Keys = ["role"] }).WaitAsync(ct);
		Check(result.Error);
		return ParseRole(result.Result.Data?.GetValueOrDefault("role")?.Value);
	}

	internal static PlayerRole ParseRole(string? value) => value switch
	{
		"admin" => PlayerRole.Admin,
		"moderator" => PlayerRole.Moderator,
		_ => PlayerRole.None
	};

	private static void Check(PlayFabError? error)
	{
		if (error != null) throw new InvalidOperationException($"PlayFab: {error.Error}");
	}
}
