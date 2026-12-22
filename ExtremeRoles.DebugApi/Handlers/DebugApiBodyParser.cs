using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal static class DebugApiBodyParser
{
	private static readonly JsonSerializerOptions readOptions = new()
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
		PropertyNameCaseInsensitive = true,
		Converters = { new JsonStringEnumConverter() },
	};

	public static bool TryDeserializeJson<T>(
		string? json,
		out T? result,
		out string error) where T : class
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			result = null;
			error = string.Empty;
			return true;
		}

		try
		{
			result = JsonSerializer.Deserialize<T>(json, readOptions);
			error = string.Empty;
			return true;
		}
		catch (JsonException ex)
		{
			result = null;
			error = $"Invalid JSON body: {ex.Message}";
			return false;
		}
		catch (NotSupportedException ex)
		{
			result = null;
			error = $"Invalid JSON body: {ex.Message}";
			return false;
		}
	}
}
