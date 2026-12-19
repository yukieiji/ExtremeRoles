using HarmonyLib;
using UnityEngine;

namespace ExtremeRoles.DebugApi.Patches.RemoveAccount;

#nullable enable

[HarmonyPatch(typeof(FriendsListButton), nameof(FriendsListButton.Awake))]
public static class FriendsListButtonPatch
{
	public static void Prefix(FriendsListButton __instance)
	{
		if (__instance != null && __instance.gameObject != null)
		{
			Object.Destroy(__instance.gameObject);
		}
	}
}
