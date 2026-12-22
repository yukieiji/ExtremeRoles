using HarmonyLib;

using ExtremeRoles.Module.SystemType;

namespace ExtremeRoles.Patches.Button;


[HarmonyPatch(typeof(AbilityButton), nameof(AbilityButton.Update))]
public static class AbilityButtonUpdatePatch
{
	public static bool Prefix(AbilityButton __instance)
	{
		if (ButtonLockSystem.IsAbilityButtonLock())
		{
			__instance.commsDown.SetActive(true);
			return false;
		}
		return true;
	}
}