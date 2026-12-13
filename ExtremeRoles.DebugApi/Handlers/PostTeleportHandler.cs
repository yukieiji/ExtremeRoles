using System;
using System.Net;

using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record TeleportRequestDto(byte? PlayerId, float? X, float? Y, byte? TargetPlayerId);

internal sealed class PostTeleportHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer is not available.");
			return;
		}

		if (!DebugApiResponse.TryReadBody(context.Request, out TeleportRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		if (body is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body is required.");
			return;
		}

		byte playerId = body.PlayerId ?? PlayerControl.LocalPlayer.PlayerId;
		Vector2 targetPos;

		if (body.TargetPlayerId.HasValue)
		{
			if (!Player.TryGetPlayerControl(body.TargetPlayerId.Value, out PlayerControl? targetPlayer))
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.NotFound, $"TargetPlayer {body.TargetPlayerId.Value} not found.");
				return;
			}
			targetPos = targetPlayer.GetTruePosition();
		}
		else if (body.X.HasValue && body.Y.HasValue)
		{
			if (!ActionRequestValidators.TryValidateTeleportCoordinates(body.X.Value, body.Y.Value, out string coordError))
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, coordError);
				return;
			}
			targetPos = new Vector2(body.X.Value, body.Y.Value);
		}
		else
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Specify X/Y or TargetPlayerId.");
			return;
		}

		Player.RpcUncheckSnap(playerId, targetPos);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Teleported player {playerId} to ({targetPos.x:F2}, {targetPos.y:F2})."));
	}
}
