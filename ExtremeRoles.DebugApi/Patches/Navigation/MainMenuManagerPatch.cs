using System;

using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Patches.Navigation;

#nullable enable

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
public static class MainMenuManagerStartPatch
{
	public static void Postfix(MainMenuManager __instance)
	{
		var controller = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<LobbyNavigationController>();
		controller.RegisterMainMenu(__instance);

		bool autoHostEnv = string.Equals(
			Environment.GetEnvironmentVariable("EXR_DEBUG_API_AUTO_HOST"),
			"1",
			StringComparison.Ordinal);

		if (ExtremeRolesDebugApiPlugin.AutoHostLobbyOnStartup.Value || autoHostEnv)
		{
			controller.RequestHostLocalLobby();
		}
	}
}
