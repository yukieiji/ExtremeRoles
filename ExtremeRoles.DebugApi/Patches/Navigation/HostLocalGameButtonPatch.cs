using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine.SceneManagement;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Patches.Navigation;

#nullable enable

internal sealed class HostLocalGameButtonPatchBody(
	ILobbyNavigationController controller,
	IDebugApiLogger logger)
{
	private readonly ILobbyNavigationController controller = controller;
	private readonly IDebugApiLogger logger = logger;

	public void Postfix(HostLocalGameButton instance)
	{
		if (instance.NetworkMode != NetworkModes.LocalGame)
		{
			return;
		}

		string sceneName = SceneManager.GetActiveScene().name;
		this.logger.LogInfo($"HostLocalGameButton.Start: name={instance.name}, scene={sceneName}, networkMode={instance.NetworkMode}");
		this.controller.RegisterHostButton(instance);

		if (this.controller.ConsumeHostRequest())
		{
			this.logger.LogInfo($"HostLocalGameButton.Start -> OnClick() on {instance.name}");
			instance.OnClick();
		}
	}
}

[HarmonyPatch(typeof(HostLocalGameButton), nameof(HostLocalGameButton.Start))]
internal static class HostLocalGameButtonPatch
{
	private static HostLocalGameButtonPatchBody? body;

	private static HostLocalGameButtonPatchBody Body =>
		body ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<HostLocalGameButtonPatchBody>();

	public static void Postfix(HostLocalGameButton __instance)
	{
		Body.Postfix(__instance);
	}
}
