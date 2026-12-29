using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using static Api.Common.Mastermind;

namespace Api.Common;

internal sealed class MastermindGame
{
	private static readonly JsonSerializerOptions Json = new();
	private readonly List<MastermindColor> secret;
	private MastermindGameState state;
	internal bool Restarted { get; }

	static MastermindGame() => ContractJson.Configure(Json);

	private MastermindGame(MastermindGameState state, List<MastermindColor> secret, bool restarted)
	{
		this.state = state;
		this.secret = secret;
		Restarted = restarted;
	}

	private static bool Valid(List<MastermindColor>? guess) =>
		guess?.Count == MASTERMIND_CODE_LENGTH && guess.Distinct().Count() == MASTERMIND_CODE_LENGTH;

	internal static MastermindGame Load(string? saved, Player player)
	{
		GamePlayer[] players = [RoomService.PublicPlayer(player)];
		if (saved != null)
		{
			JsonObject data = JsonNode.Parse(saved)!.AsObject();
			List<MastermindColor>? code = data["secret"]?.Deserialize<List<MastermindColor>>(Json);
			if (Valid(code))
			{
				MastermindGameState state = data.Deserialize<MastermindGameState>(Json)!;
				return new(state with { Players = players, Solution = null, Notes = state.Notes ?? new() }, code!, false);
			}
		}
		MastermindColor[] colors = MASTERMIND_COLORS.ToArray();
		RandomNumberGenerator.Shuffle(colors.AsSpan());
		return new(new(GamePhase.Playing, players, 0, DateTimeOffset.UtcNow, null, [], new()),
			[.. colors.Take(MASTERMIND_CODE_LENGTH)], true);
	}

	internal string Serialize()
	{
		JsonObject data = JsonSerializer.SerializeToNode(state, Json)!.AsObject();
		data["secret"] = JsonSerializer.SerializeToNode(secret, Json);
		return data.ToJsonString();
	}

	internal MastermindGameState View() => state.Phase == GamePhase.Ended ? state with { Solution = secret } : state;

	internal void Apply(GameActionRequest action)
	{
		if (state.Phase != GamePhase.Playing) return;
		JsonElement data = JsonSerializer.SerializeToElement(action.Data, Json);
		try
		{
			if (action.Action == "setNote" && data.ValueKind == JsonValueKind.Object
				&& data.TryGetProperty("color", out _) && data.TryGetProperty("note", out JsonElement note))
			{
				if (note.ValueKind == JsonValueKind.Object && note.TryGetProperty("position", out JsonElement position)
					&& (position.ValueKind != JsonValueKind.Number || !note.TryGetProperty("status", out JsonElement status)
						|| status.ValueKind != JsonValueKind.String || status.GetString() != "safe")) return;
				SetNote(data.Deserialize<MastermindNoteChange>(Json)!);
			}
			if (action.Action != "guess") return;
			List<MastermindColor>? guess = data.Deserialize<List<MastermindColor>>(Json);
			if (guess != null && Valid(guess)) Guess(guess);
		}
		catch (JsonException) { throw new ApiException(ErrorCode.InvalidData); }
		catch (NotSupportedException) { throw new ApiException(ErrorCode.InvalidData); }
	}

	private void SetNote(MastermindNoteChange change)
	{
		MastermindNotes notes = state.Notes!;
		if (change.Note is SafeNote { Position: int position } &&
			(position is < 1 or > MASTERMIND_CODE_LENGTH ||
				notes.Any(pair => pair.Key != change.Color && pair.Value is SafeNote other && other.Position == position))) return;
		if (change.Note == null) notes.Remove(change.Color);
		else notes[change.Color] = change.Note;
	}

	private void Guess(List<MastermindColor> guess)
	{
		int blacks = guess.Where((color, i) => color == secret[i]).Count();
		int whites = guess.Intersect(secret).Count() - blacks;
		MastermindTurn turn = new(guess, new(blacks, whites));
		bool won = blacks == MASTERMIND_CODE_LENGTH;
		state = state with
		{
			Turns = [.. state.Turns, turn],
			WinnerName = won ? state.Players[0].Name : null,
			Phase = won || state.Turns.Length + 1 >= MASTERMIND_MAX_ATTEMPTS ? GamePhase.Ended : GamePhase.Playing
		};
	}
}
