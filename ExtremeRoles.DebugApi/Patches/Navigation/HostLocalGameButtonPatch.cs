using BepInEx.Logging;
using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine.SceneManagement;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Patches.Navigation;

#nullable enable

[HarmonyPatch(typeof(HostLocalGameButton), nameof(HostLocalGameButton.Start))]
public static class HostLocalGameButtonPatch
{
	public static void Postfix(HostLocalGameButton __instance)
	{
		if (__instance.NetworkMode != NetworkModes.LocalGame)
		{
			return;
		}

		var controller = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<LobbyNavigationController>();
		var logger = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<ManualLogSource>();
		string sceneName = SceneManager.GetActiveScene().name;
		logger.LogInfo($"HostLocalGameButton.Start: name={__instance.name}, scene={sceneName}, networkMode={__instance.NetworkMode}");
		controller.RegisterHostButton(__instance);

		if (controller.ConsumeHostRequest())
		{
			logger.LogInfo($"HostLocalGameButton.Start -> OnClick() on {__instance.name}");
			__instance.OnClick();
		}
	}
}
