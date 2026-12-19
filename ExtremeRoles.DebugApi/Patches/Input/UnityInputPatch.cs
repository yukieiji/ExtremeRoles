using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

[HarmonyPatch(typeof(UnityEngine.Input))]
internal static class UnityInputPatch
{
	private static UnityInputPatchBody? body;

	private static UnityInputPatchBody Body =>
		body ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<UnityInputPatchBody>();

	[HarmonyPostfix]
	[HarmonyPatch(nameof(UnityEngine.Input.GetKey), typeof(KeyCode))]
	public static void GetKeyPostfix(KeyCode key, ref bool __result)
	{
		__result = Body.ResolveGetKey((int)key, __result);
	}

	[HarmonyPostfix]
	[HarmonyPatch(nameof(UnityEngine.Input.GetKeyDown), typeof(KeyCode))]
	public static void GetKeyDownPostfix(KeyCode key, ref bool __result)
	{
		__result = Body.ResolveGetKeyDown((int)key, __result);
	}

	[HarmonyPostfix]
	[HarmonyPatch(nameof(UnityEngine.Input.GetKeyUp), typeof(KeyCode))]
	public static void GetKeyUpPostfix(KeyCode key, ref bool __result)
	{
		__result = Body.ResolveGetKeyUp((int)key, __result);
	}
}
