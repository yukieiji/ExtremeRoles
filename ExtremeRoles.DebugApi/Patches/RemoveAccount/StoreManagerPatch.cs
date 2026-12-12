using HarmonyLib;

namespace ExtremeRoles.DebugApi.Patches.RemoveAccount;

#nullable enable

[HarmonyPatch(typeof(StoreManager), nameof(StoreManager.Initialize))]
public static class StoreManagerPatch
{
	public static bool Prefix()
	{
		return false;
	}
}
