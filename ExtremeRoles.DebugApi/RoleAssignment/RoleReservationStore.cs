using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.RoleAssignment;

#nullable enable

public sealed class RoleReservationStore
{
	private readonly object gate = new();
	private RoleReservationConfig? current;

	public bool HasReservation
	{
		get
		{
			lock (this.gate)
			{
				return this.current is not null && this.current.Assignments.Count > 0;
			}
		}
	}

	public RoleReservationConfig? Get()
	{
		lock (this.gate)
		{
			return this.current;
		}
	}

	public void Clear()
	{
		lock (this.gate)
		{
			this.current = null;
		}
	}

	public RoleReservationValidationResult Set(RoleReservationConfig config)
	{
		var validation = Validate(config);
		if (!validation.IsValid)
		{
			return validation;
		}

		lock (this.gate)
		{
			this.current = config;
		}
		return validation;
	}

	public static RoleReservationValidationResult Validate(RoleReservationConfig config)
	{
		var errors = new List<string>();
		if (config.Assignments.Count == 0)
		{
			errors.Add("Assignments must contain at least one entry.");
			return new RoleReservationValidationResult(false, errors);
		}

		var seenPlayers = new HashSet<byte>();
		for (int i = 0; i < config.Assignments.Count; i++)
		{
			RoleReservationEntry entry = config.Assignments[i];
			if (!seenPlayers.Add(entry.PlayerId))
			{
				errors.Add($"Duplicate PlayerId: {entry.PlayerId}");
			}

			int specifiedCount = 0;
			if (entry.SoloRoleId.HasValue)
			{
				specifiedCount++;
			}
			if (entry.CombinationType.HasValue)
			{
				specifiedCount++;
			}
			if (entry.VanillaRoleId.HasValue)
			{
				specifiedCount++;
			}

			if (specifiedCount != 1)
			{
				errors.Add($"PlayerId {entry.PlayerId}: specify exactly one of SoloRoleId, CombinationType, or VanillaRoleId.");
			}

			if (entry.CombinationType.HasValue && !entry.CombinationRoleId.HasValue)
			{
				errors.Add($"PlayerId {entry.PlayerId}: CombinationRoleId is required when CombinationType is set.");
			}

			if (!entry.CombinationType.HasValue && entry.AnotherRoleId.HasValue)
			{
				errors.Add($"PlayerId {entry.PlayerId}: AnotherRoleId can only be used with CombinationType.");
			}
		}

		return new RoleReservationValidationResult(errors.Count == 0, errors);
	}

	public static byte ResolveRequiredVanillaRole(RoleReservationEntry entry)
	{
		if (entry.VanillaRoleId.HasValue)
		{
			return entry.VanillaRoleId.Value;
		}

		// Crewmate = 0, Impostor = 1 (AmongUs.GameOptions.RoleTypes)
		return entry.IsImpostorTeam ? (byte)1 : (byte)0;
	}
}
