using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

[HarmonyPatch(typeof(KeyboardJoystick), nameof(KeyboardJoystick.Update))]
public static class KeyboardJoystickPatch
{
	private static KeyboardJoystickPatchBody? body;

	private static KeyboardJoystickPatchBody Body =>
		body ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<KeyboardJoystickPatchBody>();

	[HarmonyPrefix]
	public static void Prefix()
	{
		Body.OnUpdatePrefix(Time.deltaTime);
	}

	[HarmonyPostfix]
	public static void Postfix(KeyboardJoystick __instance)
	{
		bool canMove = PlayerControl.LocalPlayer != null &&
			PlayerControl.LocalPlayer.CanMove &&
			MeetingHud.Instance == null &&
			ExileController.Instance == null;

		Vector2 pos = PlayerControl.LocalPlayer != null
			? PlayerControl.LocalPlayer.GetTruePosition()
			: Vector2.zero;

		if (Body.TryComputeMovement(canMove, pos.x, pos.y, Time.deltaTime, out float dirX, out float dirY))
		{
			__instance.del = new Vector2(dirX, dirY);
		}
	}
}
