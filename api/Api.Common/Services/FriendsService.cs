using PlayFab.ServerModels;

namespace Api.Common;

public sealed class FriendsService(PlayFabDbContext db, IGameEvents events, ResourceLock locks)
{
	private const string Accepted = "accepted", Incoming = "incoming", Outgoing = "outgoing";

	public async Task<FriendsListResponse> ListAsync(Player player, CancellationToken ct)
	{
		List<FriendInfo> entries = await db.FriendsAsync(player.Id, ct);
		Friend[] Select(string tag) => entries.Where(f => f.Tags?.FirstOrDefault() == tag)
			.Select<FriendInfo, Friend>(f => new(f.FriendPlayFabId, !string.IsNullOrEmpty(f.TitleDisplayName)
				? f.TitleDisplayName : f.Username ?? f.FriendPlayFabId, IconType.Profile)).ToArray();
		return new(Select(Accepted), Select(Incoming), Select(Outgoing));
	}

	public Task<Empty> RequestAsync(Player player, string friendId, CancellationToken ct) =>
		ChangeAsync(player, friendId, Outgoing, ct);

	public Task<Empty> AcceptAsync(Player player, string friendId, CancellationToken ct) =>
		ChangeAsync(player, friendId, Accepted, ct);

	public Task<Empty> RemoveAsync(Player player, string friendId, CancellationToken ct) =>
		ChangeAsync(player, friendId, null, ct);

	private async Task<Empty> ChangeAsync(Player player, string friendId, string? tag, CancellationToken ct)
	{
		if (player.Type == PlayerType.Guest) throw new ApiException(ErrorCode.Forbidden);
		if (string.IsNullOrWhiteSpace(friendId) || player.Id.Equals(friendId, StringComparison.OrdinalIgnoreCase))
			throw new ApiException(ErrorCode.PlayerNotFound);
		if (tag == Outgoing)
		{
			UserAccountInfo target = await db.AccountAsync(friendId, ct);
			if (string.IsNullOrEmpty(target.Username) && string.IsNullOrEmpty(target.PrivateInfo?.Email)
				&& target.OpenIdInfo?.Count is not > 0) throw new ApiException(ErrorCode.PlayerNotFound);
			friendId = target.PlayFabId;
		}

		string pair = string.CompareOrdinal(player.Id, friendId) < 0 ? $"{player.Id}/{friendId}" : $"{friendId}/{player.Id}";
		await using IAsyncDisposable held = await locks.AcquireAsync($"friends/{pair}", ct);
		string? previous = (await db.FriendsAsync(player.Id, ct))
			.Find(f => f.FriendPlayFabId == friendId)?.Tags?.FirstOrDefault();
		if (tag == Accepted && previous != Incoming) throw new ApiException(ErrorCode.InvalidData);
		if (tag == Outgoing && previous is Accepted or Outgoing) return new();
		if (tag == Outgoing && previous == Incoming) tag = Accepted;

		await db.SetFriendAsync(player.Id, friendId, tag, ct);
		try
		{
			await db.SetFriendAsync(friendId, player.Id, tag == Outgoing ? Incoming : tag, ct);
		}
		catch
		{
			await db.SetFriendAsync(player.Id, friendId, previous, CancellationToken.None);
			throw;
		}
		if (tag == Outgoing) await events.RequestAsync(friendId, new(player.Id, player.Name, player.Icon), ct);
		else await events.FriendsChangedAsync(friendId, ct);
		return new();
	}
}
