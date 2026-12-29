using System.Text.Json;
using System.Text.Json.Serialization;

namespace Api.Common;

internal static class ContractJson
{
	internal static void Configure(JsonSerializerOptions options)
	{
		options.AllowOutOfOrderMetadataProperties = true;
		options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
		options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
		options.Converters.Add(new RoleConverter());
		options.Converters.Add(new RollValueConverter());
		options.Converters.Add(new TypeScriptEnumConverter());
		options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, false));
	}

	private sealed class TypeScriptEnumConverter : JsonConverterFactory
	{
		private static readonly JsonStringEnumConverter Converter = new(null, false);

		public override bool CanConvert(Type typeToConvert) =>
			typeToConvert.IsEnum && typeToConvert.IsDefined(typeof(TypeScriptEnumAttribute), false);

		public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
			Converter.CreateConverter(typeToConvert, options);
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
