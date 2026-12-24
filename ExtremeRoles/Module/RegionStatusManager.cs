using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using ExtremeRoles.Compat;

#nullable enable

namespace ExtremeRoles.Module;

public enum RegionStatusEnum
{
	None,
	Ng,
	MayBeOk,
	Ok,
}

public sealed class RegionStatus(
	RegionStatusEnum statusEnum,
	DateTime time)
{
	public RegionStatusEnum Status { get; } = statusEnum;
	public DateTime Time { get; } = time;

	public bool IsUpdate()
	{
		DateTime curTime = DateTime.UtcNow;
		DateTime utcTime = this.Time.Kind == DateTimeKind.Local
			? this.Time.ToUniversalTime()
			: this.Time;
		return (curTime - utcTime).TotalHours >= 1.0;
	}
}

internal readonly record struct RegionStatusTarget(
	string Name,
	string Endpoint);

public sealed class RegionStatusManager
{
	private static readonly TimeSpan requestTimeout = TimeSpan.FromSeconds(5);

	private readonly ConcurrentDictionary<string, RegionStatus> statuses = [];
	private readonly ConcurrentDictionary<string, CancellationTokenSource> updatingRegions = [];

	public bool TryGetStatus(string name, out RegionStatusEnum status)
	{
		status = RegionStatusEnum.None;
		if (!this.statuses.TryGetValue(name, out RegionStatus? regStatus) ||
			regStatus is null)
		{
			return false;
		}
		status = regStatus.Status;
		return true;
	}

	internal void Clear()
	{
		this.statuses.Clear();
		foreach (string key in this.updatingRegions.Keys.ToArray())
		{
			if (this.updatingRegions.TryRemove(key, out CancellationTokenSource? cts))
			{
				cancelAndDispose(cts);
			}
		}
	}

	public void Remove(string name)
	{
		this.statuses.TryRemove(name, out _);
		if (this.updatingRegions.TryRemove(name, out CancellationTokenSource? cts))
		{
			cancelAndDispose(cts);
		}
	}

	public void RequestUpdateIfNeeded(IEnumerable<IRegionInfo> regions)
	{
		RegionStatusTarget[] targets = collectTargets(regions).ToArray();
		if (targets.Length == 0)
		{
			return;
		}

		if (!targets.Any(t => this.shouldUpdate(t.Name) && !this.updatingRegions.ContainsKey(t.Name)))
		{
			return;
		}

		int broadcastVersion = Constants.GetBroadcastVersion();
		_ = Task.Run(async () =>
		{
			try
			{
				await this.UpdateTargetsAsync(targets, broadcastVersion).ConfigureAwait(false);
			}
			catch (Exception ex)
			{
				ExtremeRolesPlugin.Logger.LogWarning($"[RegionStatusManager] Unexpected update error: {ex.Message}");
			}
		});
	}

	internal async Task UpdateTargetsAsync(
		IEnumerable<RegionStatusTarget> targets,
		int broadcastVersion)
	{
		var tasks = new List<Task>();
		foreach (RegionStatusTarget target in targets)
		{
			if (!this.shouldUpdate(target.Name))
			{
				continue;
			}

			var cts = new CancellationTokenSource(requestTimeout);
			if (!this.updatingRegions.TryAdd(target.Name, cts))
			{
				cts.Dispose();
				continue;
			}

			tasks.Add(this.updateSingleAsync(target, broadcastVersion, cts));
		}

		if (tasks.Count > 0)
		{
			await Task.WhenAll(tasks).ConfigureAwait(false);
		}
	}

	private static IEnumerable<RegionStatusTarget> collectTargets(IEnumerable<IRegionInfo> regions)
	{
		foreach (IRegionInfo region in regions)
		{
			if (region == null|| string.IsNullOrEmpty(region.Name) || region.Servers == null)
			{
				continue;
			}

			ServerInfo? server = region.Servers.FirstOrDefault();
			if (server == null || string.IsNullOrEmpty(server.Ip))
			{
				continue;
			}

			yield return new RegionStatusTarget(region.Name, $"{server.Ip}:{server.Port}");
		}
	}

	private bool shouldUpdate(string name)
	{
		if (!this.statuses.TryGetValue(name, out RegionStatus? current) || current is null)
		{
			return true;
		}

		return current.IsUpdate();
	}

	private async Task updateSingleAsync(
		RegionStatusTarget target,
		int broadcastVersion,
		CancellationTokenSource cts)
	{
		try
		{
			if (!this.shouldUpdate(target.Name))
			{
				return;
			}

			RegionStatus nextStatus = await fetchStatusAsync(target.Endpoint, broadcastVersion, cts.Token).ConfigureAwait(false);

			if (this.updatingRegions.TryGetValue(target.Name, out CancellationTokenSource? currentCts) &&
				ReferenceEquals(currentCts, cts))
			{
				this.statuses[target.Name] = nextStatus;
			}
		}
		finally
		{
			this.updatingRegions.TryRemove(new KeyValuePair<string, CancellationTokenSource>(target.Name, cts));
			cts.Dispose();
		}
	}

	private static async Task<RegionStatus> fetchStatusAsync(
		string endpoint,
		int broadcastVersion,
		CancellationToken cancellationToken)
	{
		try
		{
			var result = await CustomServerAPI.Post(
				endpoint,
				broadcastVersion,
				cancellationToken).ConfigureAwait(false);

			if (result is null ||
				result.PostInfo is null ||
				!Enum.TryParse<RegionStatusEnum>(result.Status, out var regionStatus) ||
				!Enum.IsDefined(regionStatus))
			{
				return createStatus(RegionStatusEnum.None);
			}

			// TTL はサーバー時刻ズレの影響を受けないクライアント側の取得完了時刻で管理する
			return createStatus(regionStatus);
		}
		catch (Exception e)
		{
			ExtremeRolesPlugin.Logger?.LogWarning($"[RegionStatusManager] Failed to fetch status ({endpoint}): {e.GetType().Name}: {e.Message}");
			bool isJsonException = e is JsonException || e.GetType().Name == "JsonException";
			return createStatus(isJsonException ? RegionStatusEnum.None : RegionStatusEnum.Ng);
		}
	}

	private static void cancelAndDispose(CancellationTokenSource cts)
	{
		try
		{
			cts.Cancel();
		}
		catch (ObjectDisposedException)
		{
		}
		finally
		{
			cts.Dispose();
		}
	}

	private static RegionStatus createStatus(RegionStatusEnum status)
		=> new RegionStatus(status, DateTime.UtcNow);
}
