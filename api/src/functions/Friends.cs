using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed class FriendsController(ControllerServices services, FriendsService friends) : BaseController(services)
{
	[Function(Routes.FriendsList.Name)]
	[AuthRequired]
	public Task<FriendsListResponse> List(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.FriendsList.Method, Route = Routes.FriendsList.Path)]
		HttpRequestData request, CancellationToken ct)
	{
		return friends.ListAsync(Player, ct);
	}

	[Function(Routes.FriendsRequest.Name)]
	[AuthRequired]
	public Task<Empty> Request(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.FriendsRequest.Method, Route = Routes.FriendsRequest.Path)]
		HttpRequestData request, string friendId, CancellationToken ct)
	{
		return friends.RequestAsync(Player, friendId, ct);
	}

	[Function(Routes.FriendsAccept.Name)]
	[AuthRequired]
	public Task<Empty> Accept(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.FriendsAccept.Method, Route = Routes.FriendsAccept.Path)]
		HttpRequestData request, string friendId, CancellationToken ct)
	{
		return friends.AcceptAsync(Player, friendId, ct);
	}

	[Function(Routes.FriendsRemove.Name)]
	[AuthRequired]
	public Task<Empty> Remove(
		[HttpTrigger(AuthorizationLevel.Anonymous, Routes.FriendsRemove.Method, Route = Routes.FriendsRemove.Path)]
		HttpRequestData request, string friendId, CancellationToken ct)
	{
		return friends.RemoveAsync(Player, friendId, ct);
	}
}
