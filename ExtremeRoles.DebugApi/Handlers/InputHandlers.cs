using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Interface;
using UnityEngine;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public sealed record InputKeyRequestDto(
	string? Key,
	string? Action,
	string? Mode,
	float? DurationSeconds);

public sealed record InputMoveRequestDto(
	string? Mode,
	IReadOnlyList<string>? Keys,
	float? X,
	float? Y,
	float? TargetX,
	float? TargetY,
	float? StopDistance,
	float? DurationSeconds,
	float? TimeoutSeconds);

public readonly record struct InputStateDto(
	MovementSnapshot Movement,
	IReadOnlyList<string> ActiveKeys,
	IReadOnlyList<int> ActiveRewiredActions);

public sealed class GetKeyBindingsHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		DebugApiResponse.WriteOk(context.Response, KeyBindingResolver.GetSnapshot());
	}
}

public sealed class PostInputKeyHandler(VirtualKeyboardState virtualKeyboard) : IRequestHandler
{
	private readonly VirtualKeyboardState virtualKeyboard = virtualKeyboard;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		InputKeyRequestDto? body = DebugApiResponse.TryDeserializeBody<InputKeyRequestDto>(context.Request);
		if (body is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body is required.");
			return;
		}

		string modeStr = string.IsNullOrWhiteSpace(body.Mode) ? "tap" : body.Mode.Trim().ToLowerInvariant();
		VirtualKeyboardState kb = this.virtualKeyboard;

		KeyCode? resolvedKey = null;
		int? resolvedActionId = null;

		if (!string.IsNullOrWhiteSpace(body.Action))
		{
			if (!KeyBindingResolver.TryResolveAction(body.Action, out ResolvedActionTarget? target) || target is null)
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

		if (modeStr == "release")
		{
			if (resolvedKey.HasValue)
			{
				kb.ReleaseKey((int)resolvedKey.Value);
				foreach (int id in KeyBindingResolver.FindRewiredActionIdsForKey(resolvedKey.Value))
				{
					kb.ReleaseAction(id);
				}
			}
			if (resolvedActionId.HasValue)
			{
				kb.ReleaseAction(resolvedActionId.Value);
			}
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Key released."));
			return;
		}

		VirtualKeyMode keyMode = modeStr == "hold" ? VirtualKeyMode.Hold : VirtualKeyMode.Tap;
		if (resolvedKey.HasValue)
		{
			kb.PressKey((int)resolvedKey.Value, keyMode, body.DurationSeconds);
			foreach (int id in KeyBindingResolver.FindRewiredActionIdsForKey(resolvedKey.Value))
			{
				kb.PressAction(id, keyMode, body.DurationSeconds);
			}
		}
		if (resolvedActionId.HasValue)
		{
			kb.PressAction(resolvedActionId.Value, keyMode, body.DurationSeconds);
		}

		DebugApiResponse.WriteOk(
			context.Response,
			new ApiOkDto(true, $"Emulated {keyMode} key={resolvedKey} actionId={resolvedActionId}."));
	}
}

public sealed class PostInputMoveHandler(MovementEmulatorState movementEmulator) : IRequestHandler
{
	private readonly MovementEmulatorState movementEmulator = movementEmulator;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		InputMoveRequestDto? body = DebugApiResponse.TryDeserializeBody<InputMoveRequestDto>(context.Request);
		if (body is null)
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Request body is required.");
			return;
		}

		MovementEmulatorState emulator = this.movementEmulator;
		string modeStr = string.IsNullOrWhiteSpace(body.Mode) ? "direction" : body.Mode.Trim().ToLowerInvariant();

		if (modeStr == "walk_to" || (body.TargetX.HasValue && body.TargetY.HasValue))
		{
			if (!body.TargetX.HasValue || !body.TargetY.HasValue)
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "TargetX and TargetY are required for walk_to.");
				return;
			}
			emulator.StartWalkTo(
				body.TargetX.Value,
				body.TargetY.Value,
				body.StopDistance ?? 0.2f,
				body.TimeoutSeconds);
			DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Started walk_to movement."));
			return;
		}

		float x;
		float y;
		if (body.Keys is not null && body.Keys.Count > 0)
		{
			if (!KeyDirectionParser.TryParse(body.Keys, out x, out y, out string error))
			{
				DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, error);
				return;
			}
		}
		else if (body.X.HasValue || body.Y.HasValue)
		{
			x = body.X ?? 0.0f;
			y = body.Y ?? 0.0f;
		}
		else
		{
			DebugApiResponse.WriteError(context.Response, HttpStatusCode.BadRequest, "Specify Keys, X/Y, or TargetX/TargetY.");
			return;
		}

		emulator.StartDirection(x, y, body.DurationSeconds);
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Started direction movement."));
	}
}

public sealed class PostInputStopHandler(
	VirtualKeyboardState virtualKeyboard,
	MovementEmulatorState movementEmulator) : IRequestHandler
{
	private readonly VirtualKeyboardState virtualKeyboard = virtualKeyboard;
	private readonly MovementEmulatorState movementEmulator = movementEmulator;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		this.movementEmulator.Stop();
		this.virtualKeyboard.ClearAll();
		DebugApiResponse.WriteOk(context.Response, new ApiOkDto(true, "Stopped all emulated inputs."));
	}
}

public sealed class GetInputStateHandler(
	VirtualKeyboardState virtualKeyboard,
	MovementEmulatorState movementEmulator) : IRequestHandler
{
	private readonly VirtualKeyboardState virtualKeyboard = virtualKeyboard;
	private readonly MovementEmulatorState movementEmulator = movementEmulator;

	public Action<HttpListenerContext> Request => Handle;

	private void Handle(HttpListenerContext context)
	{
		IReadOnlyList<int> activeKeyInts = this.virtualKeyboard.GetActiveKeys();
		var keyNames = new List<string>(activeKeyInts.Count);
		for (int i = 0; i < activeKeyInts.Count; i++)
		{
			keyNames.Add(((KeyCode)activeKeyInts[i]).ToString());
		}

		DebugApiResponse.WriteOk(
			context.Response,
			new InputStateDto(
				this.movementEmulator.GetSnapshot(),
				keyNames,
				this.virtualKeyboard.GetActiveActions()));
	}
}
