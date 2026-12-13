using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record VentActionRequestDto(string? Action, int? VentId);

internal sealed class PostVentHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (PlayerControl.LocalPlayer == null || ShipStatus.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "LocalPlayer or ShipStatus is not available.");
			return;
		}

		if (!DebugApiResponse.TryReadBody(context.Request, out VentActionRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		var existingVentIds = new HashSet<int>();
		if (ShipStatus.Instance.AllVents != null)
		{
			foreach (Vent vent in ShipStatus.Instance.AllVents)
			{
				if (vent != null)
				{
					existingVentIds.Add(vent.Id);
				}
			}
		}

		if (!ActionRequestValidators.TryValidateVentAction(
			body?.Action,
			body?.VentId,
			existingVentIds,
			out VentOperation operation,
			out int ventId,
			out bool isNotFound,
			out string validationError))
		{
			HttpStatusCode status = isNotFound ? HttpStatusCode.NotFound : HttpStatusCode.BadRequest;
			DebugApiResponse.WriteError(context.Response, status, validationError);
			return;
		}

		if (operation == VentOperation.Exit)
		{
			PlayerControl.LocalPlayer.MyPhysics.RpcExitVent(ventId);
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Exited vent {ventId}."));
			return;
		}

		PlayerControl.LocalPlayer.MyPhysics.RpcEnterVent(ventId);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Entered vent {ventId}."));
	}
}
