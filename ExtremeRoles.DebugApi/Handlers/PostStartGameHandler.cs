using System;
using System.Net;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed class PostStartGameHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (AmongUsClient.Instance == null ||
			!AmongUsClient.Instance.AmHost ||
			LobbyBehaviour.Instance == null ||
			GameStartManager.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "Must be host in lobby to start game.");
			return;
		}

		GameStartManager.Instance.BeginGame();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Game start triggered."));
	}
}
