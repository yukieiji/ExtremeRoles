using BepInEx.Logging;
using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine.SceneManagement;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Patches.Navigation;

#nullable enable

[HarmonyPatch(typeof(JoinGameButton), nameof(JoinGameButton.Start))]
public static class JoinLocalGameButtonPatch
{
	public static void Postfix(JoinGameButton __instance)
	{
		if (__instance.NetworkMode != NetworkModes.LocalGame)
		{
			return;
		}

		var controller = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<LobbyNavigationController>();
		var logger = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<ManualLogSource>();
		string sceneName = SceneManager.GetActiveScene().name;
		logger.LogInfo($"JoinGameButton.Start: name={__instance.name}, scene={sceneName}, networkMode={__instance.NetworkMode}");
		controller.RegisterJoinButton(__instance);

		if (controller.ConsumeJoinRequest(out string ip))
		{
			logger.LogInfo($"JoinGameButton.Start -> OnClick() on {__instance.name} (ip={ip})");
			__instance.netAddress = ip;
			__instance.OnClick();
		}
	}
}
