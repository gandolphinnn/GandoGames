using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace api;

public sealed partial class FriendsController(ControllerServices services, FriendsService friends) : BaseController(services)
{
	[GandoFunc(nameof(Endpoints.FriendsList))]
	[AuthRequired]
	public partial Task<FriendsListResponse> List(HttpRequestData request, CancellationToken ct)
	{
		return friends.ListAsync(Player, ct);
	}

	[GandoFunc(nameof(Endpoints.FriendsRequest))]
	[AuthRequired]
	public partial Task<Empty> Request(HttpRequestData request, string friendId, CancellationToken ct)
	{
		return friends.RequestAsync(Player, friendId, ct);
	}

	[GandoFunc(nameof(Endpoints.FriendsAccept))]
	[AuthRequired]
	public partial Task<Empty> Accept(HttpRequestData request, string friendId, CancellationToken ct)
	{
		return friends.AcceptAsync(Player, friendId, ct);
	}

	[GandoFunc(nameof(Endpoints.FriendsRemove))]
	[AuthRequired]
	public partial Task<Empty> Remove(HttpRequestData request, string friendId, CancellationToken ct)
	{
		return friends.RemoveAsync(Player, friendId, ct);
	}
}
