using System;
using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

internal enum InputKeyOperationMode
{
	Tap = 0,
	Hold = 1,
	Release = 2,
}

internal sealed class InputActionRequestPlanner(IVirtualKeyboardState virtualKeyboard)
{
	private readonly IVirtualKeyboardState virtualKeyboard = virtualKeyboard;

	public static bool TryParseMode(string? rawMode, out InputKeyOperationMode mode, out string error)
	{
		if (string.IsNullOrWhiteSpace(rawMode))
		{
			mode = InputKeyOperationMode.Tap;
			error = string.Empty;
			return true;
		}

		string normalized = rawMode.Trim().ToLowerInvariant();
		switch (normalized)
		{
			case "tap":
				mode = InputKeyOperationMode.Tap;
				error = string.Empty;
				return true;
			case "hold":
				mode = InputKeyOperationMode.Hold;
				error = string.Empty;
				return true;
			case "release":
				mode = InputKeyOperationMode.Release;
				error = string.Empty;
				return true;
			default:
				mode = InputKeyOperationMode.Tap;
				error = $"Unsupported input mode: {rawMode}";
				return false;
		}
	}

	public bool TryExecute(
		InputKeyOperationMode mode,
		int? keyCode,
		int? directActionId,
		IReadOnlyList<int> keyMappedActionIds,
		float? durationSeconds,
		out string error)
	{
		if (mode == InputKeyOperationMode.Hold &&
			durationSeconds.HasValue &&
			(!float.IsFinite(durationSeconds.Value) || durationSeconds.Value <= 0.0f))
		{
			error = "DurationSeconds must be a finite positive number.";
			return false;
		}

		var uniqueActionIds = new HashSet<int>();
		for (int i = 0; i < keyMappedActionIds.Count; i++)
		{
			uniqueActionIds.Add(keyMappedActionIds[i]);
		}

		if (directActionId.HasValue)
		{
			uniqueActionIds.Add(directActionId.Value);
		}

		if (mode == InputKeyOperationMode.Release)
		{
			if (keyCode.HasValue)
			{
				this.virtualKeyboard.ReleaseKey(keyCode.Value);
			}

			foreach (int actionId in uniqueActionIds)
			{
				this.virtualKeyboard.ReleaseAction(actionId);
			}

			error = string.Empty;
			return true;
		}

		VirtualKeyMode keyMode = mode == InputKeyOperationMode.Hold
			? VirtualKeyMode.Hold
			: VirtualKeyMode.Tap;

		if (keyCode.HasValue)
		{
			this.virtualKeyboard.PressKey(keyCode.Value, keyMode, durationSeconds);
		}

		foreach (int actionId in uniqueActionIds)
		{
			this.virtualKeyboard.PressAction(actionId, keyMode, durationSeconds);
		}

		error = string.Empty;
		return true;
	}
}
