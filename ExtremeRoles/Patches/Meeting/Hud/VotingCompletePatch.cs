using HarmonyLib;
using UnityEngine;

using ExtremeRoles.Module.CustomMonoBehaviour;


namespace ExtremeRoles.Patches.Meeting.Hud;

#nullable enable

[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.VotingComplete))]
public static class MeetingHudVotingCompletedPatch
{
	public static void Postfix()
	{
		InfoOverlay.Instance.Hide();

		foreach (var body in Object.FindObjectsOfType<DeadBody>())
		{

			DelayDeadbodyCleaner.Clean(body);
		}
	}
}
