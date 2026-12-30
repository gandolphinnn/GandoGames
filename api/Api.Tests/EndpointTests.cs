using System.Text.Json;
using Api.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PlayFab;
using PlayFab.ServerModels;
using static Api.Tests.GameEngineTests;

namespace Api.Tests;

[TestClass]
[DoNotParallelize]
public sealed class EndpointTests : IGameEvents
{
	private readonly FakeTransport transport = new();
	private readonly ITransportPlugin original = PluginManager.GetPlugin<ITransportPlugin>(PluginContract.PlayFab_Transport);
	private readonly ITransportPlugin compressed = PluginManager.GetPlugin<ITransportPlugin>(PluginContract.PlayFab_Transport_Decompress);
	private readonly Dictionary<string, Dictionary<string, string>> groups = [];
	private readonly Dictionary<string, Dictionary<string, string>> friendships = [];
	private readonly Dictionary<string, IGameState> states = [];
	private readonly Player host = User("ABC");
	private readonly Player guest = User("DEF");
	private readonly IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
	{
		["PLAYFAB_TITLE_ID"] = "TEST",
		["PLAYFAB_SECRET_KEY"] = "fake",
		["AzureWebJobsStorage"] = Environment.GetEnvironmentVariable("GANDOGAMES_TEST_AZURITE") == "1"
			? "UseDevelopmentStorage=true" : null
	}).Build();
	private string? single;
	private PlayFabDbContext db = null!;
	private GameService games = null!;
	private RoomService rooms = null!;
	private FriendsService friends = null!;

	[TestInitialize]
	public void Setup()
	{
		PluginManager.SetPlugin(transport, PluginContract.PlayFab_Transport);
		PluginManager.SetPlugin(transport, PluginContract.PlayFab_Transport_Decompress);
		transport.Reply = Reply;
		db = new(config, NullLogger<PlayFabDbContext>.Instance);
		ResourceLock locks = new(config, NullLogger<ResourceLock>.Instance);
		games = new(db, this, locks);
		rooms = new(db, games, this, locks);
		friends = new(db, this, locks);
	}

	[TestCleanup]
	public void Cleanup()
	{
		PluginManager.SetPlugin(original, PluginContract.PlayFab_Transport);
		PluginManager.SetPlugin(compressed, PluginContract.PlayFab_Transport_Decompress);
	}

	private Dictionary<string, string> Edges(string id)
	{
		if (!friendships.ContainsKey(id)) friendships[id] = [];
		return friendships[id];
	}

	private string Reply(object request)
	{
		switch (request)
		{
			case GetSharedGroupDataRequest read:
				Dictionary<string, string> data = groups.GetValueOrDefault(read.SharedGroupId) ?? [];
				return JsonSerializer.Serialize(new
				{
					Data = data.Where(pair => read.Keys == null || read.Keys.Contains(pair.Key))
						.ToDictionary(pair => pair.Key, pair => new { pair.Value })
				});
			case UpdateSharedGroupDataRequest write:
				if (!groups.ContainsKey(write.SharedGroupId)) groups[write.SharedGroupId] = [];
				foreach ((string id, string value) in write.Data ?? []) groups[write.SharedGroupId][id] = value;
				foreach (string id in write.KeysToRemove ?? []) groups[write.SharedGroupId].Remove(id);
				break;
			case PlayFab.AuthenticationModels.GetEntityTokenRequest:
				return """{"Entity":{"Id":"TEST","Type":"title"},"EntityToken":"title-token","TokenExpiration":"2099-01-01T00:00:00Z"}""";
			case PlayFab.DataModels.GetObjectsRequest:
				return single == null ? "{}" : JsonSerializer.Serialize(new { Objects = new { mastermind = new { EscapedDataObject = single } } });
			case PlayFab.DataModels.SetObjectsRequest save:
				single = save.Objects.Single().EscapedDataObject;
				break;
			case GetUserAccountInfoRequest user:
				return JsonSerializer.Serialize(new { UserInfo = new { user.PlayFabId, Username = "user" } });
			case AuthenticateSessionTicketRequest:
				return """{"UserInfo":{"PlayFabId":"ABC","Username":"alice","TitleInfo":{"TitlePlayerAccount":{"Id":"entity"}}}}""";
			case GetFriendsListRequest list:
				return JsonSerializer.Serialize(new
				{
					Friends = Edges(list.PlayFabId).Select(edge => new { FriendPlayFabId = edge.Key, Tags = new[] { edge.Value } })
				});
			case SetFriendTagsRequest set:
				Edges(set.PlayFabId)[set.FriendPlayFabId] = set.Tags.Single();
				break;
			case RemoveFriendRequest remove:
				Edges(remove.PlayFabId).Remove(remove.FriendPlayFabId);
				break;
		}
		return "{}";
	}

	private static async Task Expect(ErrorCode code, Func<Task> action)
	{
		ApiException error = await Assert.ThrowsExceptionAsync<ApiException>(action);
		Assert.AreEqual(code, error.Code);
	}

	[TestMethod]
	public async Task InvalidUsernameAlwaysOverridesTheFallback()
	{
		transport.Failure = _ => new() { Error = PlayFabErrorCode.InvalidUsername, HttpCode = 400 };
		await Expect(ErrorCode.InvalidName, () => db.LoginAsync(new("user", "bad"), default));
		await Expect(ErrorCode.InvalidName, () => db.AccountAsync(host.Id, default));
		await Expect(ErrorCode.InvalidName, () => db.ProfileAsync(host.Id, default));
	}

	[TestMethod]
	public async Task InvalidParamsDependsOnOperation()
	{
		transport.Failure = _ => new() { Error = PlayFabErrorCode.InvalidParams, HttpCode = 400 };
		Assert.IsNull(await db.AuthenticateAsync("bad", default));
		await Expect(ErrorCode.PlayerNotFound, () => db.AccountAsync(host.Id, default));
		await Expect(ErrorCode.InvalidName, () => db.SetDisplayNameAsync(host.Id, "name", default));
		await Expect(ErrorCode.InvalidCredentials, () => db.LoginAsync(new("user", "bad"), default));
		await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => db.ProfileAsync(host.Id, default));
	}

	[DataTestMethod]
	[DataRow(429, PlayFabErrorCode.InvalidUsernameOrPassword)]
	[DataRow(503, PlayFabErrorCode.InvalidUsernameOrPassword)]
	[DataRow(400, PlayFabErrorCode.InvalidTitleId)]
	public async Task ServiceErrorsTakePriorityOverLoginFallback(int status, PlayFabErrorCode error)
	{
		transport.Failure = _ => new() { HttpCode = status, Error = error };
		await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => db.LoginAsync(new("test", "secret"), default));
	}

	[TestMethod]
	public async Task LinkingUsesSpecificErrorBeforeProviderFallback()
	{
		await db.AuthenticateAsync("ticket", default);
		GoogleProvider provider = new("token");
		transport.Error = PlayFabErrorCode.AccountAlreadyLinked;
		await Expect(ErrorCode.LoginMethodAlreadyLinked, () => db.LinkAsync(provider, default));
		transport.Error = PlayFabErrorCode.InvalidParams;
		await Expect(ErrorCode.InvalidProviderCredential, () => db.LinkAsync(provider, default));
	}

	[TestMethod]
	public async Task OnlyIdempotentFriendErrorsAreIgnored()
	{
		transport.Error = PlayFabErrorCode.UsersAlreadyFriends;
		await db.SetFriendAsync(host.Id, guest.Id, "accepted", default);
		Assert.IsInstanceOfType<SetFriendTagsRequest>(transport.Requests.Last());
		transport.Error = PlayFabErrorCode.UserNotFriend;
		await db.SetFriendAsync(host.Id, guest.Id, null, default);
		transport.Error = PlayFabErrorCode.UsersAlreadyFriends;
		await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => db.SetFriendAsync(host.Id, guest.Id, null, default));
	}

	[DataTestMethod]
	[DataRow(false)]
	[DataRow(true)]
	public async Task ExpiredTokenIsRefreshedAtMostOnce(bool rejectRetry)
	{
		int reads = 0;
		transport.Failure = request => request is PlayFab.DataModels.GetObjectsRequest && (++reads == 1 || rejectRetry)
			? new() { Error = PlayFabErrorCode.EntityTokenExpired, HttpCode = 401 } : null;
		if (rejectRetry)
			await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => db.ReadObjectAsync(host.EntityId, default));
		else
			Assert.IsNull(await db.ReadObjectAsync(host.EntityId, default));
		Assert.AreEqual(2, reads);
		Assert.AreEqual(2, transport.Requests.OfType<PlayFab.AuthenticationModels.GetEntityTokenRequest>().Count());
	}

	[TestMethod]
	public async Task RoomLifecycleKeepsPrivateDataOutOfStorageAndChecksMembership()
	{
		RoomData room = await rooms.CreateAsync(host, new(GameId.Poker), default);
		string id = room.Id;
		Assert.AreEqual(Limits.ROOM_ID_LENGTH, id.Length);
		Assert.IsFalse(groups["ROOMS_INDEX"][id].Contains("private@example.org"));
		await Expect(ErrorCode.NotEnoughPlayers, () => rooms.StartAsync(host, id, default));
		await Expect(ErrorCode.NotRoomHost, () => rooms.DeleteAsync(guest, id, default));
		await Expect(ErrorCode.NotInRoom, () => rooms.SendAsync(guest, id, new("hello"), default));
		await rooms.JoinAsync(guest, id, default);
		await Expect(ErrorCode.MessageEmpty, () => rooms.SendAsync(guest, id, new(" "), default));
		await rooms.SendAsync(guest, id, new(" hi "), default);
		Assert.AreEqual("hi", (await rooms.GetAsync(host, id, default)).Chat.Single().Text);
		await rooms.StartAsync(host, id, default);
		Assert.AreEqual(0, ((PokerGameState)states[host.Id]).Players[1].Cards.Length);
		Assert.AreEqual(2, ((PokerGameState)states[guest.Id]).Players[1].Cards.Length);
		await Expect(ErrorCode.NotInRoom, () => games.StateAsync(User("other"), new(GameId.Poker, id), default));
		await Expect(ErrorCode.NotRoomHost, () => games.ResetAsync(guest, new(GameId.Poker, id), default));
		await games.ActionAsync(guest, new(GameId.Poker, id, "fold", new()), default);
		PokerGameState state = (PokerGameState)(await games.StateAsync(host, new(GameId.Poker, id), default))!;
		Assert.AreEqual(PokerPhase.Showdown, state.GamePhase);
		await games.ResetAsync(host, new(GameId.Poker, id), default);
		Assert.AreEqual(GamePhase.Waiting, (await rooms.GetAsync(host, id, default)).Phase);
		await rooms.StartAsync(host, id, default);
		await rooms.LeaveAsync(host, id, default);
		RoomData remaining = await rooms.GetAsync(guest, id, default);
		Assert.AreEqual(guest.Id, remaining.HostId);
		Assert.AreEqual(GamePhase.Waiting, remaining.Phase);
		await rooms.LeaveAsync(guest, id, default);
		Assert.AreEqual(0, (await rooms.ListAsync(host, default)).Length);
	}

	[TestMethod]
	public async Task LegacyPankovRoomReturnsToLobbyWithOnlyRealPlayers()
	{
		string id = (await rooms.CreateAsync(host, new(GameId.Pankov), default)).Id;
		await rooms.JoinAsync(guest, id, default);
		await rooms.StartAsync(host, id, default);
		foreach (string index in new[] { "ROOMS_INDEX", "PANKOV_GAMES_INDEX" })
		{
			groups[index][id] = groups[index][id].Replace("\"players\":[",
				"\"players\":[{\"id\":\"old\",\"type\":\"bot\",\"icon\":\"bot\"},");
		}

		RoomData room = await rooms.GetAsync(host, id, default);
		Assert.AreEqual(GamePhase.Waiting, room.Phase);
		CollectionAssert.AreEqual(new[] { host.Id, guest.Id }, room.Players.Select(p => p.Id).ToArray());
		Assert.IsNull(await games.StateAsync(host, new(GameId.Pankov, id), default));
		Assert.AreEqual(0, (await rooms.ListRoomsAsync(default)).Games.Length);
		await rooms.StartAsync(host, id, default);
		Assert.AreEqual(2, (await games.StateAsync(host, new(GameId.Pankov, id), default))!.Players.Length);
	}

	[TestMethod]
	public async Task RoomVisibilityKicksInvitationsAndModeration()
	{
		string id = (await rooms.CreateAsync(host, new(GameId.Pankov), default)).Id;
		await rooms.SetAccessAsync(host, id, new(RoomAccessPolicy.Closed), default);
		Assert.AreEqual(0, (await rooms.ListAsync(guest, default)).Length);
		await Expect(ErrorCode.RoomNotFound, () => rooms.GetAsync(guest, id, default));
		await rooms.SetAccessAsync(host, id, new(RoomAccessPolicy.Link), default);
		await rooms.JoinAsync(guest, id, default);
		await rooms.KickAsync(host, id, guest.Id, default);
		await Expect(ErrorCode.RoomClosed, () => rooms.JoinAsync(guest, id, default));
		await rooms.InviteAsync(host, id, new(guest.Id), default);
		await rooms.JoinAsync(guest, id, default);
		await rooms.StartAsync(host, id, default);
		ModeratorRoomsListResponse list = await rooms.ListRoomsAsync(default);
		Assert.AreEqual(2, list.Rooms.Single().Players.Length);
		Assert.AreEqual(id, list.Games.Single().RoomId);
		Assert.AreEqual(0, (await rooms.DeleteGameAsync(id, new(GameId.Pankov), default)).Games.Length);
		Assert.AreEqual(0, (await rooms.DeleteRoomAsync(id, default)).Rooms.Length);
	}

	[TestMethod]
	public async Task SinglePlayerUsesTitleTokenAndPersistsNotesAcrossCalls()
	{
		await games.StateAsync(host, new(GameId.Mastermind, null), default);
		await games.ActionAsync(host, new(GameId.Mastermind, null, "setNote", new { color = "blue", note = new { status = "excluded" } }), default);
		MastermindGameState saved = (MastermindGameState)(await games.StateAsync(host, new(GameId.Mastermind, null), default))!;
		Assert.AreEqual(1, saved.Notes!.Count);
		Assert.IsNull(saved.Solution);
		Assert.AreEqual(1, transport.Requests.OfType<PlayFab.AuthenticationModels.GetEntityTokenRequest>().Count());
		Assert.AreEqual("fake", transport.Headers[0]["X-SecretKey"]);
		Assert.AreEqual("title-token", transport.Headers[1]["X-EntityToken"]);
		MastermindGameState reset = (MastermindGameState)await games.ResetAsync(host, new(GameId.Mastermind, null), default);
		Assert.AreEqual(0, reset.Notes!.Count);
	}

	[TestMethod]
	public async Task FriendshipsAreSymmetricAndReciprocalRequestsAccept()
	{
		await friends.RequestAsync(host, guest.Id, default);
		Assert.AreEqual(guest.Id, (await friends.ListAsync(host, default)).Outgoing.Single().Id);
		Assert.AreEqual(host.Id, (await friends.ListAsync(guest, default)).Incoming.Single().Id);
		await friends.RequestAsync(guest, host.Id, default);
		Assert.AreEqual(1, (await friends.ListAsync(host, default)).Friends.Length);
		await friends.RemoveAsync(host, guest.Id, default);
		Assert.AreEqual(0, (await friends.ListAsync(guest, default)).Friends.Length);
		await Expect(ErrorCode.InvalidData, () => friends.AcceptAsync(host, guest.Id, default));
		await friends.RequestAsync(host, guest.Id, default);
		await friends.AcceptAsync(guest, host.Id, default);
		Assert.AreEqual(1, (await friends.ListAsync(guest, default)).Friends.Length);
	}

	[TestMethod]
	public async Task ProfileValidatesBeforeWriteAndLinksUsingAuthenticatedTicket()
	{
		ProfileService profile = new(db);
		await Expect(ErrorCode.InvalidIcon, () => profile.UpdateAsync(host, new(null, null, (IconType)999, null), default));
		await Expect(ErrorCode.InvalidName, () => profile.UpdateAsync(host, new("  a ", null, null, null), default));
		Assert.AreEqual(0, transport.Requests.Count);
		PlayerData updated = await profile.UpdateAsync(host, new("  Alice ", Theme.Light, IconType.Paw, LangCode.It), default);
		Assert.AreEqual("Alice", updated.Name);
		Assert.AreEqual("it", transport.Requests.OfType<UpdateUserDataRequest>().Single().Data["language"]);
		await db.AuthenticateAsync("ticket-a", default);
		ProviderAddResponse response = await profile.AddMethodAsync(host, new GoogleProvider("jwt"), default);
		Assert.AreEqual("user", response.Username);
		Assert.AreEqual("ticket-a", transport.Headers[^2]["X-Authorization"]);
		await profile.DeleteAsync(host, default);
		Assert.AreEqual(host.Id, transport.Requests.OfType<PlayFab.AdminModels.DeletePlayerRequest>().Single().PlayFabId);
	}

	[TestMethod]
	public async Task RoomLockSerializesConcurrentMutationsAndReleasesAfterCancellation()
	{
		ResourceLock locks = new(config, NullLogger<ResourceLock>.Instance);
		await using (await locks.AcquireAsync("ABC123", default))
		{
			using CancellationTokenSource timeout = new(TimeSpan.FromMilliseconds(250));
			try
			{
				await using IAsyncDisposable duplicate = await locks.AcquireAsync("ABC123", timeout.Token);
				Assert.Fail("Two writers acquired the same room");
			}
			catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
		}
		using CancellationTokenSource retry = new(TimeSpan.FromSeconds(5));
		await using IAsyncDisposable held = await locks.AcquireAsync("ABC123", retry.Token);
	}

	[TestMethod]
	public async Task NegotiationRejectsImpersonationBeforeContactingHub()
	{
		await using GameHub hub = new(config);
		SignalRService signal = new(hub);
		await Expect(ErrorCode.Unauthorized, () => signal.NegotiateAsync(host.Id, guest.Id, default));
	}

	public Task StateAsync(string id, string? roomId, IGameState state, CancellationToken ct)
	{
		states[id] = state;
		return Task.CompletedTask;
	}

	public Task GroupAsync(string roomId, string userId, bool join, CancellationToken ct) => Task.CompletedTask;
	public Task RoomAsync(RoomData room, CancellationToken ct) => Task.CompletedTask;
	public Task DeletedAsync(string id, CancellationToken ct) => Task.CompletedTask;
	public Task ChatAsync(string roomId, ChatMessage message, CancellationToken ct) => Task.CompletedTask;
	public Task InviteAsync(string id, RoomData room, CancellationToken ct) => Task.CompletedTask;
	public Task RequestAsync(string id, Friend from, CancellationToken ct) => Task.CompletedTask;
	public Task FriendsChangedAsync(string id, CancellationToken ct) => Task.CompletedTask;
}
