using System;
using System.Net;

using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class PostRunTestRequest
{
	public string? Mode { get; init; }
	public string? Filter { get; init; }
}

internal sealed class PostRunTestHandler(ITestRunnerController testRunnerController) : IRequestHandler
{
	private readonly ITestRunnerController testRunnerController = testRunnerController;

	public Action<HttpListenerContext> Request => handle;

	private void handle(HttpListenerContext context)
	{
		if (!DebugApiResponse.TryReadBody(context.Request, out PostRunTestRequest? body, out string readError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, readError);
			return;
		}

		if (!this.testRunnerController.TryParseMode(body?.Mode, out DebugTestMode mode, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		if (!this.testRunnerController.TryEnqueue(mode, body?.Filter, out string enqueueError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, enqueueError);
			return;
		}

		DebugApiResponse.WriteOk(
			context.Response,
			new ApiOkDto(true, $"Queued test run: mode={mode}, filter={body?.Filter ?? "none"}."));
	}
}
