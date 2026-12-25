using System.Net.Http.Headers;
using Microsoft.Azure.Functions.Worker.Http;
using PlayFab.ServerModels;

namespace api;

public sealed class PlayerContext
{
	public Player? Current { get; internal set; }
}

public sealed class AuthService(DbContext db, PlayerContext context)
{
	public async Task<Player?> AuthenticateAsync(HttpRequestData request, CancellationToken ct)
	{
		if (!request.Headers.TryGetValues("Authorization", out IEnumerable<string>? headers)
			|| headers.ToArray() is not [string header]
			|| !AuthenticationHeaderValue.TryParse(header, out AuthenticationHeaderValue? auth)
			|| !auth.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase)
			|| string.IsNullOrWhiteSpace(auth.Parameter)) return null;

		UserAccountInfo? user = await db.AuthenticateAsync(auth.Parameter, ct);
		if (user?.PlayFabId is not { Length: > 0 } id) return null;
		Dictionary<string, UserDataRecord> data = await db.ProfileAsync(id, ct);
		string? email = user.PrivateInfo?.Email;
		bool registered = !string.IsNullOrEmpty(email) || !string.IsNullOrEmpty(user.Username)
			|| user.OpenIdInfo?.Any(p => p.ConnectionId != null) == true;

		T Preference<T>(string key) where T : struct, Enum =>
			Enum.GetValues<T>().FirstOrDefault(value =>
				value.ToString().Equals(data.GetValueOrDefault(key)?.Value, StringComparison.OrdinalIgnoreCase));

		return context.Current = new()
		{
			Id = id,
			EntityId = user.TitleInfo.TitlePlayerAccount.Id,
			Name = user.TitleInfo.DisplayName ?? user.Username ?? "",
			Username = user.Username,
			Email = email,
			Providers = user.OpenIdInfo?.Any(p => p.ConnectionId == "google") == true ? [ProviderId.Google] : [],
			Type = registered ? PlayerType.User : PlayerType.Guest,
			Role = await db.RoleAsync(id, ct),
			Theme = Preference<Theme>("theme"),
			Icon = Preference<IconType>("icon"),
			Language = Preference<LangCode>("language")
		};
	}
}
