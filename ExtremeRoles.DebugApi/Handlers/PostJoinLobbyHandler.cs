using System;
using System.Net;

using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record JoinLobbyRequestDto(string? Ip);

internal sealed class PostJoinLobbyHandler(ILobbyNavigationController controller) : IRequestHandler
{
	private readonly ILobbyNavigationController controller = controller;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		if (!DebugApiResponse.TryReadBody(context.Request, out JoinLobbyRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		string ip = string.IsNullOrWhiteSpace(body?.Ip) ? "127.0.0.1" : body.Ip;

		(bool started, string message) = this.controller.RequestJoinLocalLobby(ip);
		if (!started)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, message);
			return;
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, message));
	}
}
