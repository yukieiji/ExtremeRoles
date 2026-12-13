using System;
using System.Collections.Generic;
using System.Net;

using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct DebugTaskDto(
	uint Id,
	string TaskType,
	bool IsComplete,
	float? X,
	float? Y);

internal readonly record struct DebugTasksResponseDto(
	byte PlayerId,
	IReadOnlyList<DebugTaskDto> Tasks);

internal sealed class GetTasksHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (GameData.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "GameData is not available.");
			return;
		}

		string? playerIdQuery = context.Request.QueryString["playerId"];
		byte defaultId = PlayerControl.LocalPlayer != null ? PlayerControl.LocalPlayer.PlayerId : byte.MinValue;
		if (!ActionRequestValidators.TryParseOptionalPlayerId(playerIdQuery, defaultId, out byte targetId, out string queryError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, queryError);
			return;
		}

		if (!Player.TryGetPlayerInfo(targetId, out NetworkedPlayerInfo? info) || info.Object == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.NotFound, $"Player {targetId} not found.");
			return;
		}

		var tasks = new List<DebugTaskDto>();
		foreach (PlayerTask task in info.Object.myTasks.GetFastEnumerator())
		{
			if (task == null)
			{
				continue;
			}
			Il2CppSystem.Collections.Generic.List<Vector2>? locs = task.Locations;
			bool hasLoc = task.HasLocation && locs != null && locs.Count > 0;
			float? x = hasLoc ? locs![0].x : null;
			float? y = hasLoc ? locs![0].y : null;
			tasks.Add(new DebugTaskDto(task.Id, task.TaskType.ToString(), task.IsComplete, x, y));
		}

		DebugApiResponse.WriteOk(context.Response, new DebugTasksResponseDto(targetId, tasks));
	}
}
