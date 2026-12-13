using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.GhostRoles;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance.Il2Cpp;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using UnityEngine;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed record TeleportRequestDto(byte? PlayerId, float? X, float? Y, byte? TargetPlayerId);
public sealed record AbilityActionRequestDto(string? Slot, float? SetCooldown);
public sealed record KillRequestDto(byte? KillerId, byte TargetId, bool Unchecked = true, bool UseButton = false);
public sealed record ReportRequestDto(byte? TargetPlayerId, bool Emergency = false);
public sealed record VoteRequestDto(byte? VoterId, byte? TargetPlayerId, bool Skip = false);
public sealed record TaskActionRequestDto(byte? PlayerId, uint? TaskId, bool CompleteAll = false);
public sealed record VentActionRequestDto(string? Action, int? VentId);
public sealed record SabotageActionRequestDto(string? Action, SystemTypes? SystemType, byte? Data);

public sealed class PostTeleportHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer is not available.");
			return;
		}

		TeleportRequestDto? body = DebugApiResponse.TryDeserializeBody<TeleportRequestDto>(context.Request);
		if (body is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body is required.");
			return;
		}

		byte playerId = body.PlayerId ?? PlayerControl.LocalPlayer.PlayerId;
		Vector2 targetPos;

		if (body.TargetPlayerId.HasValue)
		{
			if (!Player.TryGetPlayerControl(body.TargetPlayerId.Value, out PlayerControl? targetPlayer))
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.NotFound, $"TargetPlayer {body.TargetPlayerId.Value} not found.");
				return;
			}
			targetPos = targetPlayer.GetTruePosition();
		}
		else if (body.X.HasValue && body.Y.HasValue)
		{
			targetPos = new Vector2(body.X.Value, body.Y.Value);
		}
		else
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Specify X/Y or TargetPlayerId.");
			return;
		}

		Player.RpcUncheckSnap(playerId, targetPos);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Teleported player {playerId} to ({targetPos.x:F2}, {targetPos.y:F2})."));
	}
}

public sealed class PostAbilityHandler(VirtualKeyboardState virtualKeyboard) : IRequestHandler
{
	private readonly VirtualKeyboardState virtualKeyboard = virtualKeyboard;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		AbilityActionRequestDto? body = DebugApiResponse.TryDeserializeBody<AbilityActionRequestDto>(context.Request);
		string slot = string.IsNullOrWhiteSpace(body?.Slot) ? "PrimaryAbility" : body.Slot;

		ExtremeAbilityButton? button = FindAbilityButton(slot);
		if (button == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.NotFound, $"Ability button not found for slot: {slot}");
			return;
		}

		if (body?.SetCooldown is not null)
		{
			button.SetCooldownTimer(body.SetCooldown.Value);
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Set cooldown of {slot} to {body.SetCooldown.Value}."));
			return;
		}

		if (button.Transform.TryGetComponent<PassiveButton>(out PassiveButton? passiveButton) &&
			passiveButton != null)
		{
			passiveButton.OnClick.Invoke();
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Clicked {slot} button directly."));
			return;
		}

		KeyCode hotKey = KeyBindingResolver.GetHotKey(button);
		this.virtualKeyboard.PressKey((int)hotKey, VirtualKeyMode.Tap, null);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Triggered {slot} via HotKey {hotKey}."));
	}

	private static ExtremeAbilityButton? FindAbilityButton(string slot)
	{
		if (string.Equals(slot, "GhostAbility", StringComparison.OrdinalIgnoreCase))
		{
			return ExtremeGhostRoleManager.GetLocalPlayerGhostRole()?.Button;
		}

		if (PlayerControl.LocalPlayer == null ||
			!ExtremeRoleManager.TryGetRole(PlayerControl.LocalPlayer.PlayerId, out SingleRoleBase? role))
		{
			return null;
		}

		if (string.Equals(slot, "SecondaryAbility", StringComparison.OrdinalIgnoreCase) &&
			role is MultiAssignRoleBase multi &&
			multi.AnotherRole is IRoleAbility anotherAbility)
		{
			return anotherAbility.Button;
		}

		return role is IRoleAbility abilityRole ? abilityRole.Button : null;
	}
}

public sealed class PostKillHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		KillRequestDto? body = DebugApiResponse.TryDeserializeBody<KillRequestDto>(context.Request);
		if (body is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body is required.");
			return;
		}

		if (PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer is not available.");
			return;
		}

		if (body.UseButton)
		{
			if (HudManager.Instance == null || HudManager.Instance.KillButton == null)
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "KillButton is not available.");
				return;
			}

			PlayerControl.LocalPlayer.SetKillTimer(0.0f);
			HudManager.Instance.KillButton.DoClick();
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Triggered KillButton.DoClick()."));
			return;
		}

		byte killerId = body.KillerId ?? PlayerControl.LocalPlayer.PlayerId;
		if (body.Unchecked)
		{
			Player.RpcUncheckMurderPlayer(killerId, body.TargetId, byte.MinValue);
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Unchecked murder {killerId} -> {body.TargetId}."));
			return;
		}

		if (!Player.TryGetPlayerControl(killerId, out PlayerControl? killer) ||
			!Player.TryGetPlayerControl(body.TargetId, out PlayerControl? target))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.NotFound, "Killer or target player not found.");
			return;
		}

		killer.CmdCheckMurder(target);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"CmdCheckMurder {killerId} -> {body.TargetId}."));
	}
}

public sealed class PostReportHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer is not available.");
			return;
		}

		ReportRequestDto? body = DebugApiResponse.TryDeserializeBody<ReportRequestDto>(context.Request);
		if (body is not null && body.Emergency)
		{
			PlayerControl.LocalPlayer.CmdReportDeadBody(null);
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Emergency meeting reported."));
			return;
		}

		if (body?.TargetPlayerId is not null)
		{
			if (!Player.TryGetPlayerInfo(body.TargetPlayerId.Value, out NetworkedPlayerInfo? info))
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.NotFound, $"Player {body.TargetPlayerId.Value} not found.");
				return;
			}
			PlayerControl.LocalPlayer.CmdReportDeadBody(info);
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Reported body of player {body.TargetPlayerId.Value}."));
			return;
		}

		PlayerControl.LocalPlayer.ReportClosest();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Triggered ReportClosest."));
	}
}

public sealed class PostVoteHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (MeetingHud.Instance == null || PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "MeetingHud is not active.");
			return;
		}

		VoteRequestDto? body = DebugApiResponse.TryDeserializeBody<VoteRequestDto>(context.Request);
		byte voterId = body?.VoterId ?? PlayerControl.LocalPlayer.PlayerId;
		byte targetId = (body?.Skip ?? true) ? (byte)253 : (body?.TargetPlayerId ?? (byte)253);

		MeetingHud.Instance.CmdCastVote(voterId, targetId);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Vote cast: {voterId} -> {targetId}."));
	}
}

public sealed class PostTaskHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer is not available.");
			return;
		}

		TaskActionRequestDto? body = DebugApiResponse.TryDeserializeBody<TaskActionRequestDto>(context.Request);
		byte playerId = body?.PlayerId ?? PlayerControl.LocalPlayer.PlayerId;
		if (!Player.TryGetPlayerControl(playerId, out PlayerControl? pc))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.NotFound, $"Player {playerId} not found.");
			return;
		}

		int completedCount = 0;
		foreach (PlayerTask task in pc.myTasks.GetFastEnumerator())
		{
			if (task == null || task.IsComplete || PlayerTask.TaskIsEmergency(task))
			{
				continue;
			}

			if (body?.CompleteAll == true || (body?.TaskId.HasValue == true && task.Id == body.TaskId.Value))
			{
				pc.RpcCompleteTask(task.Id);
				completedCount++;
				if (body?.CompleteAll != true)
				{
					break;
				}
			}
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Completed {completedCount} task(s) for player {playerId}."));
	}
}

public sealed class PostVentHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (PlayerControl.LocalPlayer == null || ShipStatus.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer or ShipStatus is not available.");
			return;
		}

		VentActionRequestDto? body = DebugApiResponse.TryDeserializeBody<VentActionRequestDto>(context.Request);
		string action = string.IsNullOrWhiteSpace(body?.Action) ? "enter" : body.Action.Trim().ToLowerInvariant();
		int ventId = body?.VentId ?? 0;

		if (action == "exit")
		{
			PlayerControl.LocalPlayer.MyPhysics.RpcExitVent(ventId);
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Exited vent {ventId}."));
			return;
		}

		PlayerControl.LocalPlayer.MyPhysics.RpcEnterVent(ventId);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Entered vent {ventId}."));
	}
}

public sealed class PostSabotageHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (ShipStatus.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "ShipStatus is not available.");
			return;
		}

		SabotageActionRequestDto? body = DebugApiResponse.TryDeserializeBody<SabotageActionRequestDto>(context.Request);
		string action = string.IsNullOrWhiteSpace(body?.Action) ? "repair_all" : body.Action.Trim().ToLowerInvariant();

		if (action == "repair_all")
		{
			GameSystem.RpcRepairAllSabotage();
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Repaired all sabotages."));
			return;
		}

		if (!body?.SystemType.HasValue ?? true)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "SystemType is required for trigger.");
			return;
		}

		ShipStatus.Instance.RpcUpdateSystem(body!.SystemType!.Value, body.Data ?? 128);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Triggered sabotage {body.SystemType.Value}."));
	}
}
