using System;

using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Patches.Navigation;

#nullable enable

internal sealed class MainMenuManagerStartPatchBody(
	ILobbyNavigationController controller,
	IDebugApiSettings settings)
{
	private readonly ILobbyNavigationController controller = controller;
	private readonly IDebugApiSettings settings = settings;

	public void Postfix(MainMenuManager instance)
	{
		this.controller.RegisterMainMenu(instance);

		string? autoHostEnv = Environment.GetEnvironmentVariable("EXR_DEBUG_API_AUTO_HOST");
		if (this.settings.ShouldAutoHostOnStartup(autoHostEnv))
		{
			this.controller.RequestHostLocalLobby();
		}
	}
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
internal static class MainMenuManagerStartPatch
{
	private static MainMenuManagerStartPatchBody? body;

	private static MainMenuManagerStartPatchBody Body =>
		body ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<MainMenuManagerStartPatchBody>();

	public static void Postfix(MainMenuManager __instance)
	{
		Body.Postfix(__instance);
	}
}
