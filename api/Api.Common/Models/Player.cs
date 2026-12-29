using System.Text.Json.Serialization;

namespace Api.Common;

public enum Theme { Dark, Light }
public enum IconType { Profile, Luck, Cookie, Paw, Pizza, Bot }
public enum LangCode { En, It }
public enum PlayerType { Guest, User, Bot }
public enum PlayerRole { None, Moderator, Admin }
public enum ProviderId { Google }

public class PlayerData
{
	/// <summary>The display name for the player.</summary>
	public required string Name { get; set; }
	public Theme Theme { get; set; }
	public IconType Icon { get; set; }
	public LangCode Language { get; set; }
}

/// <summary>Public information about a game player.</summary>
public class GamePlayer : PlayerData
{
	/// <summary>Master player account ID.</summary>
	public required string Id { get; init; }
	/// <summary>Title player account ID.</summary>
	public required string EntityId { get; init; }
	public required PlayerType Type { get; init; }
}

/// <summary>Private profile of the authenticated player.</summary>
public sealed class Player : GamePlayer
{
	public string? Username { get; init; }
	public string? Email { get; init; }
	public ProviderId[]? Providers { get; init; }
	public PlayerRole Role { get; init; }
}

public sealed record ProfileUpdateRequest(string? Name, Theme? Theme, IconType? Icon, LangCode? Language);
[JsonPolymorphic(TypeDiscriminatorPropertyName = "provider")]
[JsonDerivedType(typeof(GoogleProvider), "google")]
[JsonDerivedType(typeof(CredentialsProvider), "credentials")]
public abstract record ProviderAddRequest;
public sealed record GoogleProvider(string IdToken) : ProviderAddRequest;
public sealed record CredentialsProvider(string Username, string Email, string Password) : ProviderAddRequest;
public sealed record ProviderAddResponse(string? Username, string? Email, ProviderId[]? Providers);

public sealed record PlayerIcon(IconType Id, string Label, string Class, bool? Reserved = null);
public sealed record LangDefinition(LangCode Value, string Text, string Locale);

public static class PlayerOptions
{
	public static readonly IReadOnlyList<LangDefinition> LANGUAGES = Array.AsReadOnly<LangDefinition>([
		new(LangCode.En, "English", "en-US"),
		new(LangCode.It, "Italiano", "it-IT")
	]);

	public static readonly IReadOnlyList<PlayerIcon> PLAYER_ICONS = Array.AsReadOnly<PlayerIcon>([
		new(IconType.Profile, "Profile", "fas fa-user"),
		new(IconType.Luck, "Clover", "fas fa-clover"),
		new(IconType.Cookie, "Cookie", "fas fa-cookie-bite"),
		new(IconType.Paw, "Paw", "fas fa-paw"),
		new(IconType.Pizza, "Pizza", "fas fa-pizza-slice"),
		new(IconType.Bot, "Bot", "fas fa-robot", Reserved: true)
	]);
}
