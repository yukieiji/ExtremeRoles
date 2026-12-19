using System;
using System.Net;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class PostMeetingProceedHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"Must be host to proceed meeting.");
			return;
		}

		MeetingHud meeting = MeetingHud.Instance;
		if (meeting == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"MeetingHud is not active.");
			return;
		}

		if (meeting.state != MeetingHud.MeetingStates.Results)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				$"Meeting is in state {meeting.state}, not Results.");
			return;
		}

		PassiveButton proceedButton = meeting.ProceedButton;
		if (proceedButton == null)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.PreconditionFailed,
				"MeetingHud.ProceedButton is not available.");
			return;
		}

		proceedButton.OnClick.Invoke();
		DebugApiResponse.WriteOk(
			context.Response,
			new ApiOkDto(true, "Clicked MeetingHud.ProceedButton from Results state."));
	}
}
