using System;
using System.Net;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record KillRequestDto(byte? KillerId, byte TargetId, bool? Unchecked, bool? UseButton);

internal sealed class PostKillHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (!DebugApiResponse.TryReadBody(context.Request, out KillRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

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

		bool useButton = body.UseButton ?? false;
		if (useButton)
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
		bool uncheckedKill = body.Unchecked ?? true;
		if (uncheckedKill)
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
