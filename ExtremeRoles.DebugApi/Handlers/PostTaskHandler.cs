using System;
using System.Net;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record TaskActionRequestDto(byte? PlayerId, uint? TaskId, bool? CompleteAll);

internal sealed class PostTaskHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer is not available.");
			return;
		}

		if (!DebugApiResponse.TryReadBody(context.Request, out TaskActionRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		bool completeAll = body?.CompleteAll ?? false;
		if (!ActionRequestValidators.TryValidateTaskAction(completeAll, body?.TaskId, out string validationError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, validationError);
			return;
		}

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

			if (completeAll || (body?.TaskId.HasValue == true && task.Id == body.TaskId.Value))
			{
				pc.RpcCompleteTask(task.Id);
				completedCount++;
				if (!completeAll)
				{
					break;
				}
			}
		}

		if (!completeAll && body?.TaskId.HasValue == true && completedCount == 0)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.NotFound,
				$"Incomplete task {body.TaskId.Value} not found for player {playerId}.");
			return;
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Completed {completedCount} task(s) for player {playerId}."));
	}
}
