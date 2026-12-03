using System.Text.Json;
using Microsoft.Extensions.Configuration;
using PlayFab;
using Client = PlayFab.ClientModels;

namespace GandoGames.Api;

internal sealed class RejectedRequest : Exception { }

internal sealed class PlayFabAuth(IConfiguration config)
{
    private static readonly List<string> ProfileKeys = ["icon", "theme", "language", "role"];
    private readonly PlayFabApiSettings settings = new()
    {
        TitleId = config["PLAYFAB_TITLE_ID"],
        DeveloperSecretKey = config["PLAYFAB_SECRET_KEY"]
    };

    private PlayFabClientInstanceAPI ClientApi()
    {
        EnsureConfigured();
        return new(settings, new PlayFabAuthenticationContext());
    }

    private PlayFabServerInstanceAPI ServerApi()
    {
        EnsureConfigured();
        return new(settings);
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(settings.TitleId) || string.IsNullOrWhiteSpace(settings.DeveloperSecretKey))
            throw new InvalidOperationException("Missing PlayFab settings");
    }

    private static Client.GetPlayerCombinedInfoRequestParams Info() => new()
    {
        GetPlayerProfile = true, GetUserAccountInfo = true, GetUserData = true, UserDataKeys = ProfileKeys
    };

    private static T Value<T>(PlayFabResult<T> reply) where T : PlayFab.Internal.PlayFabResultCommon
    {
        if (reply.Error is { } error)
        {
            if (error.HttpCode is >= 400 and < 500 && error.HttpCode != 429) throw new RejectedRequest();
            throw new InvalidOperationException($"PlayFab returned {error.Error}");
        }
        return reply.Result ?? throw new InvalidOperationException("Missing PlayFab response");
    }

    private static GamePlayer Player(string id, string? name, string entityId, bool guest, Func<string,string?> get) =>
        new(id, string.IsNullOrEmpty(name) ? id : name, entityId, guest ? "guest" : "user",
            get("icon") ?? "profile", get("theme") ?? "dark", get("language") ?? "en", get("role") ?? "");

    private static AuthResponse Session(Client.LoginResult login, string? name, bool guest) =>
        new(Player(login.PlayFabId, name, login.EntityToken.Entity.Id, guest,
            key => login.InfoResultPayload?.UserData?.GetValueOrDefault(key)?.Value), login.SessionTicket);

    public async Task<AuthResponse> Login(LoginRequest input)
    {
        var result = Value(await ClientApi().LoginWithEmailAddressAsync(new()
        {
            Email = input.Email, Password = input.Password, InfoRequestParameters = Info()
        }));
        return Session(result, result.InfoResultPayload?.AccountInfo?.Username, false);
    }

    public async Task<AuthResponse> Register(RegisterRequest input)
    {
        var result = Value(await ClientApi().RegisterPlayFabUserAsync(new()
        {
            Email = input.Email, Username = input.Username, Password = input.Password, RequireBothUsernameAndEmail = true
        }));
        return new(Player(result.PlayFabId, input.Username, result.EntityToken.Entity.Id, false, _ => null), result.SessionTicket);
    }

    public async Task<AuthResponse> Guest(GuestLoginRequest input)
    {
        var client = ClientApi();
        var login = Value(await client.LoginWithCustomIDAsync(new()
        {
            CustomId = input.CustomId, CreateAccount = true, InfoRequestParameters = Info()
        }));
        var name = login.InfoResultPayload?.PlayerProfile?.DisplayName;
        if (string.IsNullOrEmpty(name))
        {
            var hash = 0;
            foreach (var c in input.CustomId) hash = (hash * 31 + c) % 1_000_000;
            name = $"Guest{hash:D6}";
            Value(await client.UpdateUserTitleDisplayNameAsync(new() { DisplayName = name }));
        }
        if (login.NewlyCreated)
        {
            const string key = "guest_player_ids";
            var server = ServerApi();
            var registry = Value(await server.GetTitleInternalDataAsync(new() { Keys = [key] }));
            var ids = JsonSerializer.Deserialize<List<string>>(registry.Data?.GetValueOrDefault(key) ?? "[]")!;
            ids.Add(login.PlayFabId);
            Value(await server.SetTitleInternalDataAsync(new() { Key = key, Value = JsonSerializer.Serialize(ids) }));
        }
        return Session(login, name, true);
    }

    public async Task<GamePlayer> Check(string ticket)
    {
        var server = ServerApi();
        var user = Value(await server.AuthenticateSessionTicketAsync(new() { SessionTicket = ticket })).UserInfo;
        var profile = Value(await server.GetUserDataAsync(new() { PlayFabId = user.PlayFabId, Keys = ProfileKeys }));
        return Player(user.PlayFabId, user.TitleInfo?.DisplayName ?? user.Username ?? "Guest",
            user.TitleInfo!.TitlePlayerAccount.Id, string.IsNullOrEmpty(user.Username),
            key => profile.Data?.GetValueOrDefault(key)?.Value);
    }
}

