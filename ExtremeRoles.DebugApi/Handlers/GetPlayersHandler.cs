using System;
using System.Collections.Generic;
using System.Net;

using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance.Il2Cpp;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct DebugPlayerPositionDto(float X, float Y);

internal readonly record struct DebugPlayerRoleDto(
	string Vanilla,
	string? ExRoleId,
	string? ExRoleName,
	string? ExTeam,
	string? AnotherRoleId,
	string? AnotherRoleName);

internal readonly record struct DebugPlayerTasksDto(int Completed, int Total);

internal readonly record struct DebugButtonLocksDto(
	bool Ability,
	bool Report,
	bool Kill);

internal readonly record struct DebugPlayerDto(
	byte PlayerId,
	string Name,
	bool IsLocal,
	bool IsDummy,
	bool IsDead,
	bool Disconnected,
	bool InVent,
	DebugPlayerPositionDto Position,
	DebugPlayerRoleDto Role,
	DebugPlayerTasksDto Tasks,
	float KillTimer);

internal readonly record struct DebugPlayersResponseDto(
	IReadOnlyList<DebugPlayerDto> Players,
	DebugButtonLocksDto LocalButtonLocks);

internal sealed class GetPlayersHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (GameData.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "GameData is not available.");
			return;
		}

		var players = new List<DebugPlayerDto>();
		byte localId = PlayerControl.LocalPlayer != null ? PlayerControl.LocalPlayer.PlayerId : byte.MaxValue;
		var localButtonLocks = new DebugButtonLocksDto(
			ButtonLockSystem.IsAbilityButtonLock(),
			ButtonLockSystem.IsReportButtonLock(),
			ButtonLockSystem.IsKillButtonLock());

		foreach (NetworkedPlayerInfo info in GameData.Instance.AllPlayers.GetFastEnumerator())
		{
			if (info == null)
			{
				continue;
			}

			PlayerControl? pc = info.Object;
			Vector2 pos = pc != null ? pc.GetTruePosition() : Vector2.zero;
			bool isDummy = pc != null && pc.isDummy;
			bool inVent = pc != null && pc.inVent;
			float killTimer = pc != null ? pc.killTimer : 0.0f;
			string vanillaRole = info.Role != null ? info.Role.Role.ToString() : "None";

			string? exRoleId = null;
			string? exRoleName = null;
			string? exTeam = null;
			string? anotherRoleId = null;
			string? anotherRoleName = null;

			if (ExtremeRoleManager.TryGetRole(info.PlayerId, out SingleRoleBase? role))
			{
				exRoleId = role.Core.Id.ToString();
				exRoleName = role.RoleName;
				exTeam = role.Core.Team.ToString();
				if (role is MultiAssignRoleBase multi && multi.AnotherRole is not null)
				{
					anotherRoleId = multi.AnotherRole.Core.Id.ToString();
					anotherRoleName = multi.AnotherRole.RoleName;
				}
			}

			(int completed, int total) = GameSystem.GetTaskInfo(info);
			players.Add(new DebugPlayerDto(
				info.PlayerId,
				info.DefaultOutfit.PlayerName,
				info.PlayerId == localId,
				isDummy,
				info.IsDead,
				info.Disconnected,
				inVent,
				new DebugPlayerPositionDto(pos.x, pos.y),
				new DebugPlayerRoleDto(
					vanillaRole,
					exRoleId,
					exRoleName,
					exTeam,
					anotherRoleId,
					anotherRoleName),
				new DebugPlayerTasksDto(completed, total),
				killTimer));
		}

		DebugApiResponse.WriteOk(
			context.Response,
			new DebugPlayersResponseDto(players, localButtonLocks));
	}
}
