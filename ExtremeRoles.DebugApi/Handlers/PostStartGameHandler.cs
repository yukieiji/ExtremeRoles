using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.GameMode;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class PostStartGameHandler(IRoleReservationStore roleReservations) : IRequestHandler
{
	private readonly IRoleReservationStore roleReservations = roleReservations;

	public Action<HttpListenerContext> Request => handle;

	private void handle(HttpListenerContext context)
	{
		if (AmongUsClient.Instance == null ||
			!AmongUsClient.Instance.AmHost ||
			LobbyBehaviour.Instance == null ||
			GameStartManager.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "Must be host in lobby to start game.");
			return;
		}

		RoleReservationConfig? config = this.roleReservations.Get();
		if (config is not null && config.Assignments.Count > 0)
		{
			if (GameData.Instance == null)
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "GameData is not available.");
				return;
			}

			var activePlayerIds = new List<byte>();
			foreach (NetworkedPlayerInfo playerInfo in GameData.Instance.AllPlayers.GetFastEnumerator())
			{
				if (playerInfo != null && !playerInfo.Disconnected)
				{
					activePlayerIds.Add(playerInfo.PlayerId);
				}
			}

			byte? xionPlayerId = ExtremeGameModeManager.Instance.EnableXion && PlayerControl.LocalPlayer != null
				? PlayerControl.LocalPlayer.PlayerId
				: null;

			RoleReservationValidationResult coverage = RoleReservationStore.ValidateCoverage(
				config,
				activePlayerIds,
				xionPlayerId);
			if (!coverage.IsValid)
			{
				DebugApiResponse.WriteError(
					context.Response,
					HttpStatusCode.PreconditionFailed,
					string.Join("; ", coverage.Errors));
				return;
			}
		}

		GameStartManager.Instance.BeginGame();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Game start triggered."));
	}
}
