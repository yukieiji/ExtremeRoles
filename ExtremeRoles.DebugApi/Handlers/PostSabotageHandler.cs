using System;
using System.Net;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record SabotageActionRequestDto(string? Action, SystemTypes? SystemType, byte? Data);

internal sealed class PostSabotageHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		if (ShipStatus.Instance == null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.PreconditionFailed, "ShipStatus is not available.");
			return;
		}

		if (!DebugApiResponse.TryReadBody(context.Request, out SabotageActionRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		if (!ActionRequestValidators.TryValidateSabotageAction(
			body?.Action,
			body?.SystemType.HasValue ?? false,
			out SabotageOperation operation,
			out string validationError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, validationError);
			return;
		}

		if (operation == SabotageOperation.RepairAll)
		{
			GameSystem.RpcRepairAllSabotage();
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Repaired all sabotages."));
			return;
		}

		SystemTypes systemType = body!.SystemType!.Value;
		ShipStatus.Instance.RpcUpdateSystem(systemType, body.Data ?? 128);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, $"Triggered sabotage {systemType}."));
	}
}
