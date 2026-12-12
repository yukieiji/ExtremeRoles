using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public readonly record struct ApiErrorDto(bool Ok, string Error);
public readonly record struct ApiOkDto(bool Ok, string Message);

public static class DebugApiResponse
{
	private static readonly JsonSerializerOptions readOptions = new()
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
		PropertyNameCaseInsensitive = true,
	};

	private static readonly JsonSerializerOptions writeOptions = new()
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		Converters = { new JsonStringEnumConverter() },
		WriteIndented = true,
	};

	public static T? TryDeserializeBody<T>(HttpListenerRequest request) where T : class
	{
		if (!request.HasEntityBody)
		{
			return null;
		}

		using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
		string jsonStr = reader.ReadToEnd();
		if (string.IsNullOrWhiteSpace(jsonStr))
		{
			return null;
		}

		return JsonSerializer.Deserialize<T>(jsonStr, readOptions);
	}

	public static void WriteOk<T>(HttpListenerResponse response, T payload)
	{
		WriteJson(response, HttpStatusCode.OK, payload);
	}

	public static void WriteError(HttpListenerResponse response, HttpStatusCode statusCode, string error)
	{
		WriteJson(response, statusCode, new ApiErrorDto(false, error));
	}

	private static void WriteJson<T>(HttpListenerResponse response, HttpStatusCode statusCode, T payload)
	{
		response.StatusCode = (int)statusCode;
		response.ContentType = "application/json";
		response.ContentEncoding = Encoding.UTF8;

		using var stream = new MemoryStream();
		JsonSerializer.Serialize(stream, payload, writeOptions);
		response.Close(stream.ToArray(), false);
	}
}
