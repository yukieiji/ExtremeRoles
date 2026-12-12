using System;
using System.Net;

using ExtremeRoles.Module.Interface;
using UnityEngine;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed class PostReturnLobbyHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		GameObject navObj = GameObject.Find("EndGameNavigation");
		if (navObj == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "EndGameNavigation is not active.");
			return;
		}

		if (!navObj.TryGetComponent<EndGameNavigation>(out var nav))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "EndGameNavigation component not found.");
			return;
		}

		nav.NextGame();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Returning to lobby."));
	}
}
