using System;
using System.Net;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed class PostEndGameHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		if (AmongUsClient.Instance == null ||
			!AmongUsClient.Instance.AmHost ||
			LobbyBehaviour.Instance != null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "Must be host in active game to force end.");
			return;
		}

		GameSystem.ForceEndGame();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Force end game triggered."));
	}
}
