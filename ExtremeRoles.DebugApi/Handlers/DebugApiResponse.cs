using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct ApiErrorDto(bool Ok, string Error);
internal readonly record struct ApiOkDto(bool Ok, string Message);

internal static class DebugApiResponse
{
	private static readonly JsonSerializerOptions writeOptions = new()
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		Converters = { new JsonStringEnumConverter() },
		WriteIndented = true,
	};

	public static bool TryReadBody<T>(
		HttpListenerRequest request,
		out T? body,
		out string error) where T : class
	{
		if (!request.HasEntityBody)
		{
			body = null;
			error = string.Empty;
			return true;
		}

		using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
		string jsonStr = reader.ReadToEnd();
		return DebugApiBodyParser.TryDeserializeJson(jsonStr, out body, out error);
	}

	public static T? TryDeserializeBody<T>(HttpListenerRequest request) where T : class
	{
		TryReadBody(request, out T? body, out string _);
		return body;
	}

	public static void WriteOk<T>(HttpListenerResponse response, T payload)
	{
		writeJson(response, HttpStatusCode.OK, payload);
	}

	public static void WriteError(HttpListenerResponse response, HttpStatusCode statusCode, string error)
	{
		writeJson(response, statusCode, new ApiErrorDto(false, error));
	}

	private static void writeJson<T>(HttpListenerResponse response, HttpStatusCode statusCode, T payload)
	{
		response.StatusCode = (int)statusCode;
		response.ContentType = IRequestHandler.JsonContent;
		response.ContentEncoding = Encoding.UTF8;

		using var stream = new MemoryStream();
		JsonSerializer.Serialize(stream, payload, writeOptions);
		response.Close(stream.ToArray(), false);
	}
}
