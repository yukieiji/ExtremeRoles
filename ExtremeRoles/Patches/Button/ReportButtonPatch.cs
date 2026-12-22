using HarmonyLib;

using ExtremeRoles.Module.SystemType;

namespace ExtremeRoles.Patches.Button;


[HarmonyPatch(typeof(ReportButton), nameof(ReportButton.SetActive))]
public static class ReportButtonSetActivePatch
{
	public static bool Prefix(ReportButton __instance)
	{
		if (ButtonLockSystem.IsReportButtonLock())
		{
			__instance.SetDisabled();
			return false;
		}
		return true;
	}
}