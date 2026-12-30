using PlayFab;
using PlayFab.ServerModels;

namespace Api.Common;

public sealed partial class PlayFabDbContext
{
	internal async Task<UserAccountInfo> AccountAsync(string id, CancellationToken ct)
	{
		PlayFabResult<GetUserAccountInfoResult> result = await Server.GetUserAccountInfoAsync(new() { PlayFabId = id }).WaitAsync(ct);
		return ErrorCatcher(result, ErrorCode.PlayerNotFound).UserInfo
			?? throw new ApiException(ErrorCode.PlayerNotFound);
	}

	internal async Task UpdateAsync(string id, Dictionary<string, string> data, CancellationToken ct)
	{
		ErrorCatcher(await Server.UpdateUserDataAsync(new() { PlayFabId = id, Data = data }).WaitAsync(ct));
	}

	internal async Task DeletePlayerAsync(string id, CancellationToken ct)
	{
		ErrorCatcher(await Admin.DeletePlayerAsync(new() { PlayFabId = id }).WaitAsync(ct));
	}

	internal async Task LinkAsync(ProviderAddRequest request, CancellationToken ct)
	{
		switch (request)
		{
			case CredentialsProvider credentials:
				ErrorCatcher(await Client.AddUsernamePasswordAsync(new()
				{
					Username = credentials.Username, Email = credentials.Email, Password = credentials.Password
				}).WaitAsync(ct), ErrorCode.InvalidData);
				break;
			case GoogleProvider google:
				ErrorCatcher(await Client.LinkOpenIdConnectAsync(new()
				{
					ConnectionId = "google", IdToken = google.IdToken, ForceLink = false
				}).WaitAsync(ct), ErrorCode.InvalidProviderCredential);
				break;
			default:
				throw new ApiException(ErrorCode.InvalidProviderCredential);
		}
	}

	internal async Task<List<FriendInfo>> FriendsAsync(string id, CancellationToken ct)
	{
		GetFriendsListResult result = ErrorCatcher(await Server.GetFriendsListAsync(new() { PlayFabId = id }).WaitAsync(ct));
		return result.Friends ?? [];
	}

	internal async Task SetFriendAsync(string owner, string friend, string? tag, CancellationToken ct)
	{
		PlayFabResult<EmptyResponse> result = tag == null
			? await Server.RemoveFriendAsync(new() { PlayFabId = owner, FriendPlayFabId = friend }).WaitAsync(ct)
			: await Server.AddFriendAsync(new() { PlayFabId = owner, FriendPlayFabId = friend }).WaitAsync(ct);

		PlayFabErrorCode alreadyApplied = tag == null ? PlayFabErrorCode.UserNotFriend : PlayFabErrorCode.UsersAlreadyFriends;
		try { ErrorCatcher(result); }
		catch (InvalidOperationException) when (result.Error.Error == alreadyApplied) { }

		if (tag == null) return;
		ErrorCatcher(await Server.SetFriendTagsAsync(new()
		{
			PlayFabId = owner, FriendPlayFabId = friend, Tags = [tag]
		}).WaitAsync(ct));
	}
}
