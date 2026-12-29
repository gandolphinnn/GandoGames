using System.Text.Json.Serialization;

namespace Api.Common;

public enum MastermindColor { Red, Green, Blue, Yellow, Purple, Cyan }

public static class Mastermind
{
	public const int MASTERMIND_CODE_LENGTH = 4;
	public const int MASTERMIND_MAX_ATTEMPTS = 9;
	public static readonly IReadOnlyList<MastermindColor> MASTERMIND_COLORS = Array.AsReadOnly(Enum.GetValues<MastermindColor>());
}

public sealed record MastermindResult(int Blacks, int Whites);
public sealed record MastermindTurn(List<MastermindColor> Guess, MastermindResult Result);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "status")]
[JsonDerivedType(typeof(ExcludedNote), "excluded")]
[JsonDerivedType(typeof(SafeNote), "safe")]
public abstract record MastermindNote;
public sealed record ExcludedNote : MastermindNote;
public sealed record SafeNote(int? Position = null) : MastermindNote;
public sealed record MastermindNoteChange(MastermindColor Color,
	[property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] MastermindNote? Note);
public sealed class MastermindNotes : Dictionary<MastermindColor, MastermindNote>;

public sealed record MastermindGameState(GamePhase Phase, GamePlayer[] Players, int CurrentPlayerIndex,
	DateTimeOffset StartedAt, string? WinnerName, MastermindTurn[] Turns,
	MastermindNotes? Notes = null, List<MastermindColor>? Solution = null)
	: GameState<GamePlayer>(Phase, Players, CurrentPlayerIndex, StartedAt, WinnerName);
