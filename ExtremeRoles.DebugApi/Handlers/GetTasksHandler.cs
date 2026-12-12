using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public readonly record struct DebugTaskDto(
	uint Id,
	string TaskType,
	bool IsComplete,
	float? X,
	float? Y);

public readonly record struct DebugTasksResponseDto(
	byte PlayerId,
	IReadOnlyList<DebugTaskDto> Tasks);

public sealed class GetTasksHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (GameData.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "GameData is not available.");
			return;
		}

		string? playerIdQuery = context.Request.QueryString["playerId"];
		byte targetId = PlayerControl.LocalPlayer != null ? PlayerControl.LocalPlayer.PlayerId : byte.MinValue;
		if (!string.IsNullOrWhiteSpace(playerIdQuery) && byte.TryParse(playerIdQuery, out byte parsed))
		{
			targetId = parsed;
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
			var locs = task.Locations;
			bool hasLoc = task.HasLocation && locs != null && locs.Count > 0;
			float? x = hasLoc ? locs![0].x : null;
			float? y = hasLoc ? locs![0].y : null;
			tasks.Add(new DebugTaskDto(task.Id, task.TaskType.ToString(), task.IsComplete, x, y));
		}

		DebugApiResponse.WriteOk(context.Response, new DebugTasksResponseDto(targetId, tasks));
	}
}
