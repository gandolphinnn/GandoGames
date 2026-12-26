using System.Text.Json;
using System.Text.Json.Serialization;

namespace api;

internal static class ContractJson
{
	internal static void Configure(JsonSerializerOptions options)
	{
		options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
		options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
		options.Converters.Add(new RoleConverter());
		options.Converters.Add(new RollValueConverter());
		options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false));
	}

	// The existing client uses an empty string for players without a privileged role.
	private sealed class RoleConverter : JsonConverter<PlayerRole>
	{
		public override PlayerRole Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
			reader.GetString() switch
			{
				"" => PlayerRole.None,
				"moderator" => PlayerRole.Moderator,
				"admin" => PlayerRole.Admin,
				_ => throw new JsonException()
			};

		public override void Write(Utf8JsonWriter writer, PlayerRole value, JsonSerializerOptions options) =>
			writer.WriteStringValue(value == PlayerRole.None ? "" : JsonNamingPolicy.CamelCase.ConvertName(value.ToString()));
	}
}
