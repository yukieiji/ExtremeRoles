using HarmonyLib;

namespace ExtremeRoles.DebugApi.Patches.RemoveAccount;

#nullable enable

[HarmonyPatch(typeof(AccountManager), nameof(AccountManager.CanPlayOnline))]
public static class AccountManagerCanPlayOnlinePatch
{
	public static bool Prefix(out bool __result)
	{
		__result = true;
		return false;
	}
}

[HarmonyPatch(typeof(AccountManager), nameof(AccountManager.OnSceneLoaded))]
public static class AccountManagerOnSceneLoadedPatch
{
	public static void Postfix(AccountManager __instance)
	{
		if (__instance.privacyPolicyBg != null)
		{
			__instance.privacyPolicyBg.SetActive(false);
		}
		if (__instance.waitingText != null)
		{
			__instance.waitingText.SetActive(false);
		}
		if (__instance.postLoadWaiting != null)
		{
			__instance.postLoadWaiting.SetActive(false);
		}
	}
}
