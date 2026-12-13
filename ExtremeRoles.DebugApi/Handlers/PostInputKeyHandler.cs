using System;
using System.Collections.Generic;
using System.Net;

using UnityEngine;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal sealed record InputKeyRequestDto(
	string? Key,
	string? Action,
	string? Mode,
	float? DurationSeconds);

internal sealed class PostInputKeyHandler(
	IKeyBindingResolver keyBindingResolver,
	InputActionRequestPlanner planner) : IRequestHandler
{
	private readonly IKeyBindingResolver keyBindingResolver = keyBindingResolver;
	private readonly InputActionRequestPlanner planner = planner;

	public Action<HttpListenerContext> Request => this.handle;

	private void handle(HttpListenerContext context)
	{
		if (!DebugApiResponse.TryReadBody(context.Request, out InputKeyRequestDto? body, out string parseError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, parseError);
			return;
		}

		if (body is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body is required.");
			return;
		}

		if (!InputActionRequestPlanner.TryParseMode(body.Mode, out InputKeyOperationMode mode, out string modeError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, modeError);
			return;
		}

		KeyCode? resolvedKey = null;
		int? resolvedActionId = null;

		if (!string.IsNullOrWhiteSpace(body.Action))
		{
			if (!this.keyBindingResolver.TryResolveAction(body.Action, out ResolvedActionTarget? target) || target is null)
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, $"Unknown action: {body.Action}");
				return;
			}
			resolvedKey = target.Key;
			resolvedActionId = target.RewiredActionId;
		}
		else if (!string.IsNullOrWhiteSpace(body.Key))
		{
			if (!Enum.TryParse(body.Key, true, out KeyCode parsedKey))
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, $"Invalid KeyCode: {body.Key}");
				return;
			}
			resolvedKey = parsedKey;
		}
		else
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Specify either Key or Action.");
			return;
		}

		IReadOnlyList<int> keyMappedActionIds = resolvedKey.HasValue
			? this.keyBindingResolver.FindRewiredActionIdsForKey(resolvedKey.Value)
			: Array.Empty<int>();

		if (!this.planner.TryExecute(
			mode,
			resolvedKey.HasValue ? (int)resolvedKey.Value : null,
			resolvedActionId,
			keyMappedActionIds,
			body.DurationSeconds,
			out string execError))
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, execError);
			return;
		}

		if (mode == InputKeyOperationMode.Release)
		{
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Key released."));
			return;
		}

		DebugApiResponse.WriteOk(
			context.Response,
			new ApiOkDto(true, $"Emulated {mode} key={resolvedKey} actionId={resolvedActionId}."));
	}
}
