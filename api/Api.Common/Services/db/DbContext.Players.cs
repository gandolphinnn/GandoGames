using PlayFab;
using PlayFab.ServerModels;

namespace Api.Common;

public sealed partial class DbContext
{
	private PlayFabAdminInstanceAPI? admin;
	private PlayFabAdminInstanceAPI Admin => admin ??= new(new PlayFabApiSettings
	{
		TitleId = Required("PLAYFAB_TITLE_ID"),
		DeveloperSecretKey = Required("PLAYFAB_SECRET_KEY")
	});

	internal async Task<UserAccountInfo> AccountAsync(string id, CancellationToken ct)
	{
		PlayFabResult<GetUserAccountInfoResult> result = await Server.GetUserAccountInfoAsync(new() { PlayFabId = id }).WaitAsync(ct);
		if (result.Error?.Error is PlayFabErrorCode.AccountNotFound or PlayFabErrorCode.InvalidParams)
			throw new ApiException(ErrorCode.PlayerNotFound);
		Check(result.Error);
		return result.Result.UserInfo ?? throw new ApiException(ErrorCode.PlayerNotFound);
	}

	internal async Task UpdateAsync(string id, Dictionary<string, string> data, CancellationToken ct)
	{
		Check((await Server.UpdateUserDataAsync(new() { PlayFabId = id, Data = data }).WaitAsync(ct)).Error);
	}

	internal async Task DeletePlayerAsync(string id, CancellationToken ct)
	{
		Check((await Admin.DeletePlayerAsync(new() { PlayFabId = id }).WaitAsync(ct)).Error);
	}

	internal async Task LinkAsync(ProviderAddRequest request, CancellationToken ct)
	{
		PlayFabError? error = request switch
		{
			CredentialsProvider credentials => (await Client.AddUsernamePasswordAsync(new()
			{
				Username = credentials.Username, Email = credentials.Email, Password = credentials.Password
			}).WaitAsync(ct)).Error,
			GoogleProvider google => (await Client.LinkOpenIdConnectAsync(new()
			{
				ConnectionId = "google", IdToken = google.IdToken, ForceLink = false
			}).WaitAsync(ct)).Error,
			_ => throw new ApiException(ErrorCode.InvalidProviderCredential)
		};
		if (error == null) return;
		if (error.HttpCode is >= 500 or 429) Check(error);
		throw new ApiException(error.Error switch
		{
			PlayFabErrorCode.AccountAlreadyLinked or PlayFabErrorCode.LinkedAccountAlreadyClaimed or
				PlayFabErrorCode.LinkedIdentifierAlreadyClaimed => ErrorCode.LoginMethodAlreadyLinked,
			PlayFabErrorCode.InvalidEmailAddress => ErrorCode.InvalidEmail,
			PlayFabErrorCode.EmailAddressNotAvailable => ErrorCode.EmailTaken,
			PlayFabErrorCode.InvalidUsername => ErrorCode.InvalidName,
			PlayFabErrorCode.UsernameNotAvailable => ErrorCode.NameTaken,
			_ => request is GoogleProvider ? ErrorCode.InvalidProviderCredential : ErrorCode.InvalidData
		});
	}

	internal async Task<List<FriendInfo>> FriendsAsync(string id, CancellationToken ct)
	{
		PlayFabResult<GetFriendsListResult> result = await Server.GetFriendsListAsync(new() { PlayFabId = id }).WaitAsync(ct);
		Check(result.Error);
		return result.Result.Friends ?? [];
	}

	internal async Task SetFriendAsync(string owner, string friend, string? tag, CancellationToken ct)
	{
		if (tag == null)
		{
			PlayFabError? removed = (await Server.RemoveFriendAsync(new()
			{
				PlayFabId = owner, FriendPlayFabId = friend
			}).WaitAsync(ct)).Error;
			if (removed?.Error != PlayFabErrorCode.UserNotFriend) Check(removed);
			return;
		}
		PlayFabError? added = (await Server.AddFriendAsync(new()
		{
			PlayFabId = owner, FriendPlayFabId = friend
		}).WaitAsync(ct)).Error;
		if (added?.Error != PlayFabErrorCode.UsersAlreadyFriends) Check(added);
		Check((await Server.SetFriendTagsAsync(new()
		{
			PlayFabId = owner, FriendPlayFabId = friend, Tags = [tag]
		}).WaitAsync(ct)).Error);
	}
}
