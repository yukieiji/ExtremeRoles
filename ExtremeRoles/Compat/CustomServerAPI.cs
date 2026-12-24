using System;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

#nullable enable

namespace ExtremeRoles.Compat;

public sealed class CustomServerAPIRequest
{
	[JsonPropertyName("version")]
	public int Version { get; init; }
}

public sealed class CustomServerPostInfo
{
	[JsonPropertyName("version")]
	public int Version { get; init; }

	[JsonPropertyName("at")]
	public DateTime At { get; init; }

	public override string ToString()
		=> $"from : [{Version} ({At})]";
}

public sealed class CustomServerAPIResponse
{
	[JsonPropertyName("status")]
	public string Status { get; init; } = string.Empty;

	[JsonPropertyName("version")]
	public string? Version { get; init; }

	[JsonPropertyName("post_info")]
	public CustomServerPostInfo? PostInfo { get; init; }
}

public static class CustomServerAPI
{
	public static Task<CustomServerAPIResponse?> Post(string url)
		=> Post(url, Constants.GetBroadcastVersion(), CancellationToken.None);

	public static async Task<CustomServerAPIResponse?> Post(
		string url,
		int broadcastVersion,
		CancellationToken cancellationToken)
	{
		bool hasScheme =
			url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
			url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
		string normalizedUrl = (hasScheme ? url : $"http://{url}").TrimEnd('/');

		using var response = await ExtremeRolesPlugin.Instance.Http.PostAsJsonAsync(
			$"{normalizedUrl}/api/compat",
			new CustomServerAPIRequest() { Version = broadcastVersion },
			cancellationToken).ConfigureAwait(false);
		response.EnsureSuccessStatusCode();

		return await response.Content.ReadFromJsonAsync<CustomServerAPIResponse>(
			cancellationToken: cancellationToken).ConfigureAwait(false);
	}
}
