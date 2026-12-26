using System;
using System.Net;

using ExtremeRoles.DebugApi.Recording;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class GetRecordHandler(
	IScreenRecordingController recordingController) : IRequestHandler
{
	private readonly IScreenRecordingController recordingController = recordingController;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		RecordingStatusSnapshot status = this.recordingController.GetStatus();
		DebugApiResponse.WriteOk(context.Response, status);
	}
}

internal sealed class PostRecordHandler(
	IScreenRecordingController recordingController) : IRequestHandler
{
	private readonly IScreenRecordingController recordingController = recordingController;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		if (!DebugApiResponse.TryReadBody(context.Request, out RecordingToggleRequestDto? body, out string readError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, readError);
			return;
		}

		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(body);
		if (!plan.Ok)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, plan.Error);
			return;
		}

		RecordingControlResult result = plan.Command switch
		{
			RecordingCommand.Start => this.recordingController.Start(plan.DirectoryOverride),
			RecordingCommand.Stop => this.recordingController.Stop(),
			_ => this.recordingController.Toggle(plan.DirectoryOverride),
		};

		if (!result.Ok)
		{
			DebugApiResponse.WriteError(
				context.Response,
				HttpStatusCode.BadRequest,
				result.Error ?? "Failed to update recording state.");
			return;
		}

		DebugApiResponse.WriteOk(context.Response, result);
	}
}
