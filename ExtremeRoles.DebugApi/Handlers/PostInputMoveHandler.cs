using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record InputMoveRequestDto(
	string? Mode,
	IReadOnlyList<string>? Keys,
	float? X,
	float? Y,
	float? TargetX,
	float? TargetY,
	float? StopDistance,
	float? DurationSeconds,
	float? TimeoutSeconds);

internal sealed class PostInputMoveHandler(InputMoveRequestPlanner planner) : IRequestHandler
{
	private readonly InputMoveRequestPlanner planner = planner;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		if (!DebugApiResponse.TryReadBody(context.Request, out InputMoveRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		if (body is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body is required.");
			return;
		}

		if (!this.planner.TryExecute(
			body.Mode,
			body.Keys,
			body.X,
			body.Y,
			body.TargetX,
			body.TargetY,
			body.StopDistance,
			body.DurationSeconds,
			body.TimeoutSeconds,
			out string message,
			out string error))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, error);
			return;
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, message));
	}
}
