using PlayFab.ServerModels;
using System.Text.Json;

namespace Api.Common;

public sealed class ProfileService(PlayFabDbContext db)
{
	public async Task<PlayerData> UpdateAsync(Player player, ProfileUpdateRequest body, CancellationToken ct)
	{
		if (body.Icon is IconType icon && !PlayerOptions.PLAYER_ICONS.Any(i => i.Id == icon && i.Reserved != true))
			throw new ApiException(ErrorCode.InvalidIcon);
		if (body.Language is LangCode language && !PlayerOptions.LANGUAGES.Any(l => l.Value == language))
			throw new ApiException(ErrorCode.InvalidLanguage);
		string name = body.Name?.Trim() ?? player.Name;
		if (body.Name != null && name.Length is < Limits.DISPLAY_NAME_MIN_LENGTH or > Limits.DISPLAY_NAME_MAX_LENGTH)
			throw new ApiException(ErrorCode.InvalidName);
		if (name != player.Name) await db.SetDisplayNameAsync(player.Id, name, ct);

		Dictionary<string, string> data = [];
		if (body.Theme != null) data["theme"] = JsonNamingPolicy.CamelCase.ConvertName(body.Theme.ToString()!);
		if (body.Icon != null) data["icon"] = JsonNamingPolicy.CamelCase.ConvertName(body.Icon.ToString()!);
		if (body.Language != null) data["language"] = JsonNamingPolicy.CamelCase.ConvertName(body.Language.ToString()!);
		if (data.Count > 0) await db.UpdateAsync(player.Id, data, ct);
		return new()
		{
			Name = name, Theme = body.Theme ?? player.Theme, Icon = body.Icon ?? player.Icon,
			Language = body.Language ?? player.Language
		};
	}

	public async Task<ProviderAddResponse> AddMethodAsync(Player player, ProviderAddRequest body, CancellationToken ct)
	{
		if (body is CredentialsProvider credentials)
		{
			if (!string.IsNullOrEmpty(player.Username)) throw new ApiException(ErrorCode.LoginMethodAlreadyLinked);
			AuthService.ValidateCredentials(new(credentials.Username, credentials.Email, credentials.Password));
		}
		if (body is GoogleProvider google)
		{
			if (player.Providers?.Contains(ProviderId.Google) == true) throw new ApiException(ErrorCode.LoginMethodAlreadyLinked);
			if (string.IsNullOrWhiteSpace(google.IdToken)) throw new ApiException(ErrorCode.InvalidProviderCredential);
		}
		await db.LinkAsync(body, ct);
		UserAccountInfo account = await db.AccountAsync(player.Id, ct);
		return new(account.Username, account.PrivateInfo?.Email,
			account.OpenIdInfo?.Any(p => p.ConnectionId == "google") == true ? [ProviderId.Google] : []);
	}

	public async Task<Empty> DeleteAsync(Player player, CancellationToken ct)
	{
		await db.DeletePlayerAsync(player.Id, ct);
		return new();
	}
}
