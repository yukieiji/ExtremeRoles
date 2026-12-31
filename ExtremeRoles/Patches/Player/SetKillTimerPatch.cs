using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

using ExtremeRoles.Core.Abstract;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface.Status;

using PlayerHelper = ExtremeRoles.Helper.Player;

#nullable enable

namespace ExtremeRoles.Patches.Player;

public sealed class PlayerControlSetKillTimerPatchBody(
	IGameProgress progress,
	IGameRuntime runtime)
{
	private readonly IGameProgress _progress = progress;
	private readonly IGameRuntime _runtime = runtime;

	public bool Prefix(PlayerControl __instance, float time)
	{
		if (!(
				_progress.IsRoleSetUpEnd &&
				_runtime.TryGetGameContext(out var ctx) &&
				ctx.Roles.TryGetRole(__instance.PlayerId, out var role)
			))
		{
			return true;
		}

		float killCool = PlayerHelper.DefaultKillCoolTime;
		if (killCool <= 0f)
		{
			return false;
		}

		float maxTime = role.TryGetKillCool(out float otherKillCool) ? otherKillCool : killCool;
		float offset = role.Status is IKillCoolOffset killCoolOffset ? killCoolOffset.Offset : 0f;

		// オフセットを加味したクールタイムの上限を設定
		__instance.killTimer = Mathf.Clamp(time + offset, 0f, maxTime + offset);
		HudManager.Instance.KillButton.SetCoolDown(__instance.killTimer, maxTime);

		return false;
	}
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.SetKillTimer))]
public static class PlayerControlSetKillTimerPatch
{
	private static PlayerControlSetKillTimerPatchBody? body;

	private static PlayerControlSetKillTimerPatchBody getBody()
	{
		if (body is null)
		{
			body = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<PlayerControlSetKillTimerPatchBody>();
		}
		return body;
	}

	public static bool Prefix(
		PlayerControl __instance,
		[HarmonyArgument(0)] float time)
	{
		return getBody().Prefix(__instance, time);
	}
}
