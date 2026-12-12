using System;
using System.Net;

using ExtremeRoles.DebugApi.State;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed class PostHostLobbyHandler(LobbyNavigationController lobbyNavigation) : IRequestHandler
{
	private readonly LobbyNavigationController lobbyNavigation = lobbyNavigation;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		var (started, message) = this.lobbyNavigation.RequestHostLocalLobby();
		if (!started)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, message);
			return;
		}

		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, message));
	}
}
