using System;
using System.Net;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed class PostMeetingProceedHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		MeetingHud meeting = MeetingHud.Instance;
		if (meeting == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"MeetingHud is not active.");
			return;
		}

		if (string.Equals(meeting.state.ToString(), "Results", StringComparison.Ordinal))
		{
			meeting.Close();
			DebugApiResponse.WriteOk(
				context.Response,
				new ApiOkDto(true, "Proceeded meeting from Results state."));
			return;
		}

		DebugApiResponse.WriteOk(
			context.Response,
			new ApiOkDto(false, $"Meeting is in state {meeting.state}, not Results."));
	}
}
