using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

internal sealed class InputMoveRequestPlanner(IMovementEmulatorState movementEmulator)
{
	private readonly IMovementEmulatorState movementEmulator = movementEmulator;

	public bool TryExecute(
		string? rawMode,
		IReadOnlyList<string>? keys,
		float? x,
		float? y,
		float? targetX,
		float? targetY,
		float? stopDistance,
		float? durationSeconds,
		float? timeoutSeconds,
		out string message,
		out string error)
	{
		string modeStr;
		if (string.IsNullOrWhiteSpace(rawMode))
		{
			modeStr = targetX.HasValue && targetY.HasValue ? "walk_to" : "direction";
		}
		else
		{
			modeStr = rawMode.Trim().ToLowerInvariant();
		}

		if (modeStr == "walk_to")
		{
			if (!targetX.HasValue || !targetY.HasValue)
			{
				message = string.Empty;
				error = "TargetX and TargetY are required for walk_to.";
				return false;
			}

			if (!this.movementEmulator.TryStartWalkTo(
				targetX.Value,
				targetY.Value,
				stopDistance ?? 0.2f,
				timeoutSeconds,
				out error))
			{
				message = string.Empty;
				return false;
			}

			message = "Started walk_to movement.";
			return true;
		}

		if (modeStr != "direction")
		{
			message = string.Empty;
			error = $"Unsupported move mode: {rawMode}";
			return false;
		}

		float dirX;
		float dirY;
		if (keys is not null && keys.Count > 0)
		{
			if (!KeyDirectionParser.TryParse(keys, out dirX, out dirY, out error))
			{
				message = string.Empty;
				return false;
			}
		}
		else if (x.HasValue || y.HasValue)
		{
			dirX = x ?? 0.0f;
			dirY = y ?? 0.0f;
		}
		else
		{
			message = string.Empty;
			error = "Specify Keys, X/Y, or TargetX/TargetY.";
			return false;
		}

		if (!this.movementEmulator.TryStartDirection(dirX, dirY, durationSeconds, out error))
		{
			message = string.Empty;
			return false;
		}

		message = "Started direction movement.";
		return true;
	}
}
