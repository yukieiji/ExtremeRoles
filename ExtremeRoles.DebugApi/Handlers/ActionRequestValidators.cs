using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal enum VentOperation
{
	Enter = 0,
	Exit = 1,
}

internal enum SabotageOperation
{
	RepairAll = 0,
	Trigger = 1,
}

internal readonly record struct ValidatedSpawnPlan(IReadOnlyList<string> Names);

internal static class ActionRequestValidators
{
	public static bool TryValidateAbilityCooldown(float? setCooldown, out string error)
	{
		if (!setCooldown.HasValue)
		{
			error = string.Empty;
			return true;
		}

		if (!float.IsFinite(setCooldown.Value) || setCooldown.Value < 0.0f)
		{
			error = "SetCooldown must be a finite non-negative number.";
			return false;
		}

		error = string.Empty;
		return true;
	}

	public static bool TryValidateTeleportCoordinates(float x, float y, out string error)
	{
		if (!float.IsFinite(x) || !float.IsFinite(y))
		{
			error = "Teleport X and Y must be finite numbers.";
			return false;
		}

		error = string.Empty;
		return true;
	}

	public static bool TryValidateTaskAction(bool completeAll, uint? taskId, out string error)
	{
		if (!completeAll && !taskId.HasValue)
		{
			error = "Specify CompleteAll=true or TaskId.";
			return false;
		}

		error = string.Empty;
		return true;
	}

	public static bool TryValidateVentAction(
		string? rawAction,
		int? ventId,
		IReadOnlySet<int> existingVentIds,
		out VentOperation operation,
		out int resolvedVentId,
		out bool isNotFound,
		out string error)
	{
		string normalized = string.IsNullOrWhiteSpace(rawAction)
			? "enter"
			: rawAction.Trim().ToLowerInvariant();

		if (normalized == "enter")
		{
			operation = VentOperation.Enter;
		}
		else if (normalized == "exit")
		{
			operation = VentOperation.Exit;
		}
		else
		{
			operation = VentOperation.Enter;
			resolvedVentId = 0;
			isNotFound = false;
			error = $"Unsupported vent action: {rawAction}";
			return false;
		}

		resolvedVentId = ventId ?? 0;
		if (!existingVentIds.Contains(resolvedVentId))
		{
			isNotFound = true;
			error = $"Vent {resolvedVentId} not found.";
			return false;
		}

		isNotFound = false;
		error = string.Empty;
		return true;
	}

	public static bool TryValidateSabotageAction(
		string? rawAction,
		bool hasSystemType,
		out SabotageOperation operation,
		out string error)
	{
		string normalized = string.IsNullOrWhiteSpace(rawAction)
			? "repair_all"
			: rawAction.Trim().ToLowerInvariant();

		if (normalized == "repair_all")
		{
			operation = SabotageOperation.RepairAll;
			error = string.Empty;
			return true;
		}

		if (normalized == "trigger")
		{
			operation = SabotageOperation.Trigger;
			if (!hasSystemType)
			{
				error = "SystemType is required for trigger.";
				return false;
			}

			error = string.Empty;
			return true;
		}

		operation = SabotageOperation.RepairAll;
		error = $"Unsupported sabotage action: {rawAction}";
		return false;
	}

	public static bool TryValidateSpawnDummies(
		int? count,
		string? prefix,
		IReadOnlyList<string>? names,
		int currentPlayerCount,
		int maxPlayers,
		out ValidatedSpawnPlan plan,
		out string error)
	{
		int remainingCapacity = maxPlayers - currentPlayerCount;
		if (remainingCapacity <= 0)
		{
			plan = new ValidatedSpawnPlan([]);
			error = $"Lobby is already full ({currentPlayerCount}/{maxPlayers}).";
			return false;
		}

		if (names is not null)
		{
			if (names.Count == 0)
			{
				plan = new ValidatedSpawnPlan([]);
				error = "Names must not be empty.";
				return false;
			}

			if (names.Count > remainingCapacity)
			{
				plan = new ValidatedSpawnPlan([]);
				error = $"Cannot spawn {names.Count} dummy player(s): remaining capacity is {remainingCapacity}.";
				return false;
			}

			var validatedNames = new List<string>(names.Count);
			for (int i = 0; i < names.Count; i++)
			{
				if (string.IsNullOrWhiteSpace(names[i]))
				{
					plan = new ValidatedSpawnPlan([]);
					error = $"Names[{i}] must not be empty.";
					return false;
				}
				validatedNames.Add(names[i]);
			}

			plan = new ValidatedSpawnPlan(validatedNames);
			error = string.Empty;
			return true;
		}

		int resolvedCount = count ?? 1;
		if (resolvedCount <= 0)
		{
			plan = new ValidatedSpawnPlan([]);
			error = "Count must be greater than 0.";
			return false;
		}

		if (resolvedCount > remainingCapacity)
		{
			plan = new ValidatedSpawnPlan([]);
			error = $"Cannot spawn {resolvedCount} dummy player(s): remaining capacity is {remainingCapacity}.";
			return false;
		}

		string resolvedPrefix = string.IsNullOrWhiteSpace(prefix) ? "Bot_" : prefix;
		var generatedNames = new List<string>(resolvedCount);
		for (int i = 0; i < resolvedCount; i++)
		{
			generatedNames.Add($"{resolvedPrefix}{i}");
		}

		plan = new ValidatedSpawnPlan(generatedNames);
		error = string.Empty;
		return true;
	}

	public static bool TryParseOptionalPlayerId(
		string? queryValue,
		byte defaultPlayerId,
		out byte playerId,
		out string error)
	{
		if (string.IsNullOrWhiteSpace(queryValue))
		{
			playerId = defaultPlayerId;
			error = string.Empty;
			return true;
		}

		if (byte.TryParse(queryValue, out byte parsed))
		{
			playerId = parsed;
			error = string.Empty;
			return true;
		}

		playerId = defaultPlayerId;
		error = $"Invalid playerId: {queryValue}";
		return false;
	}
}
