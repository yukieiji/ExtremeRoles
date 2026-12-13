using System;
using System.Net;

using UnityEngine;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed class PostReturnLobbyHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		GameObject navObj = GameObject.Find("EndGameNavigation");
		if (navObj == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "EndGameNavigation is not active.");
			return;
		}

		if (!navObj.TryGetComponent<EndGameNavigation>(out EndGameNavigation? nav))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "EndGameNavigation component not found.");
			return;
		}

		nav.NextGame();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Returning to lobby."));
	}
}
