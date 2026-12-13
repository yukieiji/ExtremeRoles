using System;
using System.Net;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record VoteRequestDto(byte? VoterId, byte? TargetPlayerId, bool? Skip);

internal sealed class PostVoteHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (MeetingHud.Instance == null || PlayerControl.LocalPlayer == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "MeetingHud is not active.");
			return;
		}

		if (!DebugApiResponse.TryReadBody(context.Request, out VoteRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		byte voterId = body?.VoterId ?? PlayerControl.LocalPlayer.PlayerId;
		bool skip = body?.Skip ?? false;
		byte targetId = skip ? (byte)253 : (body?.TargetPlayerId ?? (byte)253);

		MeetingHud.Instance.CmdCastVote(voterId, targetId);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Vote cast: {voterId} -> {targetId}."));
	}
}
