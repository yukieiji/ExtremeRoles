using System;
using System.Net;

using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class PostHostLobbyHandler(ILobbyNavigationController lobbyNavigation) : IRequestHandler
{
	private readonly ILobbyNavigationController lobbyNavigation = lobbyNavigation;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		(bool started, string message) = this.lobbyNavigation.RequestHostLocalLobby();
		if (!started)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, message);
			return;
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, message));
	}
}
