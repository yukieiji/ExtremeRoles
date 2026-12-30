using System;
using System.Collections.Generic;
using System.Net;

using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance.Il2Cpp;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct DebugPlayerDto(
	byte PlayerId,
	string Name,
	bool IsLocal,
	bool IsDummy,
	bool IsDead,
	bool Disconnected,
	bool InVent,
	float X,
	float Y,
	string VanillaRole,
	string? ExRoleId,
	string? ExRoleName,
	string? ExTeam,
	string? AnotherRoleId,
	string? AnotherRoleName,
	int CompletedTasks,
	int TotalTasks,
	float KillTimer);

internal readonly record struct DebugPlayersResponseDto(IReadOnlyList<DebugPlayerDto> Players);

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
				exRoleName = role.GetRoleName();
				exTeam = role.Core.Team.ToString();
				if (role is MultiAssignRoleBase multi && multi.AnotherRole is not null)
				{
					anotherRoleId = multi.AnotherRole.Core.Id.ToString();
					anotherRoleName = multi.AnotherRole.GetRoleName();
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
				pos.x,
				pos.y,
				vanillaRole,
				exRoleId,
				exRoleName,
				exTeam,
				anotherRoleId,
				anotherRoleName,
				completed,
				total,
				killTimer));
		}

		DebugApiResponse.WriteOk(context.Response, new DebugPlayersResponseDto(players));
	}
}
