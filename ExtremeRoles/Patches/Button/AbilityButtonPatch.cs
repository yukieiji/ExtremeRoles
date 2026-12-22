using HarmonyLib;

using ExtremeRoles.Module.SystemType;

namespace ExtremeRoles.Patches.Button;


[HarmonyPatch(typeof(SecondaryAbilityButton), nameof(SecondaryAbilityButton.Update))]
public static class SecondaryAbilityButtonUpdatePatch
{
	public static bool Prefix(SecondaryAbilityButton __instance)
	{
		if (ButtonLockSystem.IsAbilityButtonLock())
		{
			__instance.commsDown.SetActive(true);
			return false;
		}
		return true;
	}
}