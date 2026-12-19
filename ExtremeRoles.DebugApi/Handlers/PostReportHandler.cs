using System;
using System.Net;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record ReportRequestDto(byte? TargetPlayerId, bool? Emergency);

internal sealed class PostReportHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer is not available.");
			return;
		}

		if (!DebugApiResponse.TryReadBody(context.Request, out ReportRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		if (body?.Emergency == true)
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
