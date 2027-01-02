using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record SpawnDummiesRequestDto(
	int? Count,
	string? Prefix,
	IReadOnlyList<string>? Names);

internal sealed class PostSpawnDummiesHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (AmongUsClient.Instance == null ||
			!AmongUsClient.Instance.AmHost ||
			LobbyBehaviour.Instance == null ||
			GameData.Instance == null ||
			PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "Must be host in lobby to spawn dummies.");
			return;
		}

		if (hasNonHostRealPlayer(PlayerControl.LocalPlayer.PlayerId))
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"Cannot spawn dummies when real players other than host are in the lobby.");
			return;
		}

		if (!DebugApiResponse.TryReadBody(context.Request, out SpawnDummiesRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		int currentPlayerCount = GameData.Instance.AllPlayers.Count;
		int maxPlayers = GameSystem.VanillaMaxPlayerNum;

		if (!ActionRequestValidators.TryValidateSpawnDummies(
			body?.Count,
			body?.Prefix,
			body?.Names,
			currentPlayerCount,
			maxPlayers,
			out ValidatedSpawnPlan plan,
			out string validationError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, validationError);
			return;
		}

		for (int i = 0; i < plan.Names.Count; i++)
		{
			GameSystem.SpawnDummyPlayer(plan.Names[i]);
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Spawned {plan.Names.Count} dummy player(s)."));
	}

	private static bool hasNonHostRealPlayer(byte hostPlayerId)
	{
		foreach (NetworkedPlayerInfo info in GameData.Instance.AllPlayers.GetFastEnumerator())
		{
			if (info == null || info.Disconnected || info.PlayerId == hostPlayerId)
			{
				continue;
			}

			if (info.Object == null || !info.Object.isDummy)
			{
				return true;
			}
		}

		return false;
	}
}
