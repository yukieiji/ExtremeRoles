using System.Collections.Generic;
using System.Linq;

using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.Extension.Manager;

namespace ExtremeRoles.Module;

#nullable enable

public interface ICustomRegionProvider
{
	IReadOnlyList<IRegionInfo> Provide();
}

public sealed class DefaultCustomRegionProvider : ICustomRegionProvider
{
	public IReadOnlyList<IRegionInfo> Provide()
	{
		return [
			createStaticRegion(
				IRegionInfoExtension.ExROfficialServerTokyoManinName,
				"168.138.196.31", 22023, false), // Only ExtremeRoles!!
			createStaticRegion(
				IRegionInfoExtension.FullCustomServerName,
				ClientOption.Instance.Ip.Value,
				ClientOption.Instance.Port.Value, false),
		];
	}

	private static IRegionInfo createStaticRegion(
		string name, string ip, ushort port, bool useDtls)
	{
		ServerInfo[] servers = [new ServerInfo(name, ip, port, useDtls)];
		if (ip.StartsWith("https"))
		{
			return new StaticHttpRegionInfo(
				name, StringNames.NoTranslation, ip, servers).Cast<IRegionInfo>();
		}
		else
		{
			return new DnsRegionInfo(
				ip, name, StringNames.NoTranslation, servers).Cast<IRegionInfo>();
		}
	}
}

public static class CustomRegion
{
	public static IRegionInfo? EditableServer =>
		ServerManager.Instance.AvailableRegions.FirstOrDefault(
			x => x.Name == IRegionInfoExtension.FullCustomServerName);

	private static readonly Dictionary<string, IRegionInfo> curCustomRegion = [];
	private static readonly RegionStatusManager statusMng = new();

	private static IReadOnlyList<IRegionInfo> newCustomRegion =>
		ExtremeRolesPlugin.Instance.Provider.GetRequiredService<ICustomRegionProvider>().Provide();

	public static bool TryGetStatus(string name, out RegionStatusEnum status)
		=> statusMng.TryGetStatus(name, out status);

	public static void EnsureAdded()
	{
		ServerManager serverMngr = ServerManager.Instance;
		if (serverMngr == null || serverMngr.AvailableRegions == null)
		{
			return;
		}

		bool allRegistered =
			curCustomRegion.Count > 0 &&
			curCustomRegion.Values.All(expected =>
				serverMngr.AvailableRegions.Any(r =>
					r != null &&
					r.Name == expected.Name &&
					r.TranslateName == expected.TranslateName));

		IRegionInfo? currentRegion = serverMngr.CurrentRegion;
		bool currentRegionValid =
			currentRegion == null ||
			serverMngr.AvailableRegions.Any(r =>
				r != null &&
				r.Name == currentRegion.Name &&
				r.TranslateName == currentRegion.TranslateName);

		if (allRegistered && currentRegionValid)
		{
			return;
		}

		Add();
	}

	public static void Add()
	{
		ServerManager serverMngr = ServerManager.Instance;
		IRegionInfo? currentRegion = serverMngr.CurrentRegion;

		foreach (IRegionInfo region in newCustomRegion)
		{
			if (currentRegion != null && region.Name == currentRegion.Name)
			{
				currentRegion = region;
			}

			serverMngr.AddOrUpdateRegion(region);
			curCustomRegion[region.Name] = region;
		}

		if (currentRegion == null)
		{
			return;
		}

		// 存在しないサーバーが選択されていた場合、東京サーバーを自動選択するようにする
		if (!serverMngr.AvailableRegions.Any(
				x =>
					x.Name == currentRegion.Name &&
					x.TranslateName == currentRegion.TranslateName))
		{
			currentRegion =
				curCustomRegion.TryGetValue(
					IRegionInfoExtension.ExROfficialServerTokyoManinName, out var region) &&
				region != null ? region : serverMngr.AvailableRegions.FirstOrDefault();
		}

		if (currentRegion == null)
		{
			return;
		}

		serverMngr.SetRegion(currentRegion);
	}

	public static void UpdateStatus()
	{
		statusMng.RequestUpdateIfNeeded(curCustomRegion.Values);
	}

	public static void UpdateEditorableRegion()
	{
		var newRegions = ServerManager.Instance.AvailableRegions.Where(
			r => !(
					r.Name == IRegionInfoExtension.ExROfficialServerTokyoManinName ||
					r.Name == IRegionInfoExtension.FullCustomServerName
				));
		ServerManager.Instance.AvailableRegions = newRegions.ToArray();
		Add();
		statusMng.Remove(IRegionInfoExtension.FullCustomServerName);
		UpdateStatus();
	}

	public static void ReSelect(ServerManager instance)
	{
		var curRegion = instance.CurrentRegion;
		if (curRegion != null &&
			curCustomRegion.TryGetValue(curRegion.Name, out var target))
		{
			instance.CurrentRegion = target;
		}
	}
}
