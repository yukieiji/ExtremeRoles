using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine.SceneManagement;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Patches.Navigation;

#nullable enable

internal sealed class JoinLocalGameButtonPatchBody(
	ILobbyNavigationController controller,
	IDebugApiLogger logger)
{
	private readonly ILobbyNavigationController controller = controller;
	private readonly IDebugApiLogger logger = logger;

	public void Postfix(JoinGameButton instance)
	{
		if (instance.NetworkMode != NetworkModes.LocalGame)
		{
			return;
		}

		string sceneName = SceneManager.GetActiveScene().name;
		this.logger.LogInfo($"JoinGameButton.Start: name={instance.name}, scene={sceneName}, networkMode={instance.NetworkMode}");
		this.controller.RegisterJoinButton(instance);

		if (this.controller.ConsumeJoinRequest(out string ip))
		{
			this.logger.LogInfo($"JoinGameButton.Start -> OnClick() on {instance.name} (ip={ip})");
			instance.netAddress = ip;
			instance.OnClick();
		}
	}
}

[HarmonyPatch(typeof(JoinGameButton), nameof(JoinGameButton.Start))]
internal static class JoinLocalGameButtonPatch
{
	private static JoinLocalGameButtonPatchBody? body;

	private static JoinLocalGameButtonPatchBody Body =>
		body ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<JoinLocalGameButtonPatchBody>();

	public static void Postfix(JoinGameButton __instance)
	{
		Body.Postfix(__instance);
	}
}
