using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct MeetingPlayerVoteDto(
	byte PlayerId,
	bool AmDead,
	bool DidVote);

internal readonly record struct DebugMeetingDto(
	bool IsMeeting,
	string State,
	IReadOnlyList<MeetingPlayerVoteDto> Players);

internal sealed class GetMeetingHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (MeetingHud.Instance == null)
		{
			DebugApiResponse.WriteOk(
				context.Response,
				new DebugMeetingDto(false, "None", Array.Empty<MeetingPlayerVoteDto>()));
			return;
		}

		var states = new List<MeetingPlayerVoteDto>();
		foreach (PlayerVoteArea pva in MeetingHud.Instance.playerStates)
		{
			if (pva == null)
			{
				continue;
			}
			states.Add(new MeetingPlayerVoteDto(
				pva.PlayerId,
				pva.AmDead,
				pva.DidVote));
		}

		DebugApiResponse.WriteOk(
			context.Response,
			new DebugMeetingDto(true, MeetingHud.Instance.state.ToString(), states));
	}
}
