using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Api.Common;

public enum RollValue
{
	R31 = 31, R32 = 32, R41 = 41, R42 = 42, R43 = 43, R51 = 51, R52 = 52,
	R53 = 53, R54 = 54, R61 = 61, R62 = 62, R63 = 63, R64 = 64, R65 = 65,
	R11 = 11, R22 = 22, R33 = 33, R44 = 44, R55 = 55, R66 = 66, Pankov = 21
}

internal sealed class RollValueConverter : JsonConverter<RollValue>
{
	public override RollValue Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
		reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int roll) && Enum.IsDefined((RollValue)roll)
			? (RollValue)roll : throw new JsonException("Invalid Pankov roll.");

	public override void Write(Utf8JsonWriter writer, RollValue value, JsonSerializerOptions options) =>
		writer.WriteNumberValue((int)value);
}

public enum PankovPhase
{
	[JsonStringEnumMemberName("turn-start")] TurnStart,
	Rolled, Result,
	[JsonStringEnumMemberName("game-over")] GameOver
}

public sealed class PankovPlayer : GamePlayer
{
	public int Lives { get; set; } = Pankov.INITIAL_LIVES;
}

public sealed record RevealResult(RollValue Declared, RollValue Actual, bool WasLying, int LoserIndex, int LivesLost);
public sealed record PankovTurn(int PlayerIndex, RollValue Declaration,
	[property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] RollValue? BeatedRoll,
	[property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] RollValue? ActualRoll);

public sealed record PankovGameState(GamePhase Phase, PankovPlayer[] Players, int CurrentPlayerIndex,
	DateTimeOffset StartedAt, string? WinnerName, PankovPhase GamePhase,
	[property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] PankovTurn? PreviousTurn,
	[property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] RollValue? CurrentRoll,
	int PankovStreak, RevealResult? RevealResult = null)
	: GameState<PankovPlayer>(Phase, Players, CurrentPlayerIndex, StartedAt, WinnerName);

public static class Pankov
{
	public const int INITIAL_LIVES = 8;
	public const RollValue PANKOV_VALUE = RollValue.Pankov;

	/// <summary>Declarations ordered from weakest to strongest.</summary>
	public static readonly IReadOnlyList<RollValue> ROLL_VALUES = Array.AsReadOnly<RollValue>([
		RollValue.R31, RollValue.R32, RollValue.R41, RollValue.R42, RollValue.R43,
		RollValue.R51, RollValue.R52, RollValue.R53, RollValue.R54,
		RollValue.R61, RollValue.R62, RollValue.R63, RollValue.R64, RollValue.R65,
		RollValue.R11, RollValue.R22, RollValue.R33, RollValue.R44, RollValue.R55, RollValue.R66, PANKOV_VALUE
	]);

	private static readonly Dictionary<int, int> Ranks = ROLL_VALUES
		.Select((roll, index) => (roll, index)).ToDictionary(pair => (int)pair.roll, pair => pair.index);

	public static int GetRank(int value) => Ranks.GetValueOrDefault(value, -1);
	public static int GetRank(RollValue value) => GetRank((int)value);
	public static RollValue[] GetValidDeclarations(RollValue? previousDeclaration) =>
		ROLL_VALUES.Skip(previousDeclaration.HasValue ? GetRank(previousDeclaration.Value) : 0).ToArray();

	public static RollValue RollPankovDices()
	{
		int first = RandomNumberGenerator.GetInt32(1, 7);
		int second = RandomNumberGenerator.GetInt32(1, 7);
		return (RollValue)(10 * Math.Max(first, second) + Math.Min(first, second));
	}

	public static string FormatValue(RollValue value)
	{
		if (value == PANKOV_VALUE) return "Pankov!";
		int high = (int)value / 10;
		int low = (int)value % 10;
		return high == low ? $"Pair of {high}s" : $"{high}-{low}";
	}

	public static double SuccessProbability(RollValue roll, RollValue toBeat)
	{
		static int Outcomes(RollValue value) => (int)value % 11 == 0 ? 1 : 2;
		return (double)Outcomes(roll) / ROLL_VALUES.Skip(GetRank(toBeat)).Sum(Outcomes);
	}
}
