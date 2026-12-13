using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

[HarmonyPatch(typeof(Rewired.Player))]
internal static class RewiredPlayerPatch
{
	private static RewiredPlayerPatchBody? body;

	private static RewiredPlayerPatchBody Body =>
		body ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<RewiredPlayerPatchBody>();

	[HarmonyPostfix]
	[HarmonyPatch(nameof(Rewired.Player.GetButton), typeof(int))]
	public static void GetButtonIntPostfix(Rewired.Player __instance, int actionId, ref bool __result)
	{
		__result = Body.ResolveGetButton(actionId, __instance == KeyboardJoystick.player, __result);
	}

	[HarmonyPostfix]
	[HarmonyPatch(nameof(Rewired.Player.GetButtonDown), typeof(int))]
	public static void GetButtonDownIntPostfix(Rewired.Player __instance, int actionId, ref bool __result)
	{
		__result = Body.ResolveGetButtonDown(actionId, __instance == KeyboardJoystick.player, __result);
	}

	[HarmonyPostfix]
	[HarmonyPatch(nameof(Rewired.Player.GetButtonUp), typeof(int))]
	public static void GetButtonUpIntPostfix(Rewired.Player __instance, int actionId, ref bool __result)
	{
		__result = Body.ResolveGetButtonUp(actionId, __instance == KeyboardJoystick.player, __result);
	}
}
