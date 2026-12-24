using System.Collections.Generic;
using System.Linq;

namespace ExtremeRoles.DebugApi.RoleAssignment;

#nullable enable

internal interface IRoleReservationStore
{
	bool HasReservation { get; }
	RoleReservationConfig? Get();
	void Clear();
	RoleReservationValidationResult Set(
		RoleReservationConfig config,
		IReadOnlyDictionary<byte, CombinationGroupRequirement> combinationRequirements);
}

internal sealed class RoleReservationStore : IRoleReservationStore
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

	public RoleReservationValidationResult Set(
		RoleReservationConfig config,
		IReadOnlyDictionary<byte, CombinationGroupRequirement> combinationRequirements)
	{
		RoleReservationValidationResult validation = Validate(config, combinationRequirements);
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

	public static RoleReservationValidationResult Validate(
		RoleReservationConfig config,
		IReadOnlyDictionary<byte, CombinationGroupRequirement> combinationRequirements)
	{
		var errors = new List<string>();
		if (config.Assignments.Count == 0)
		{
			errors.Add("Assignments must contain at least one entry.");
			return new RoleReservationValidationResult(false, errors);
		}

		var seenPlayers = new HashSet<byte>();
		var combGroups = new Dictionary<(byte CombType, int GroupId), List<int>>();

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

			if (entry.CombinationType.HasValue && entry.CombinationRoleId.HasValue)
			{
				var groupKey = (entry.CombinationType.Value, entry.GroupId ?? 0);
				if (!combGroups.TryGetValue(groupKey, out List<int>? roleIds))
				{
					roleIds = new List<int>();
					combGroups.Add(groupKey, roleIds);
				}
				roleIds.Add(entry.CombinationRoleId.Value);
			}
		}

		foreach (KeyValuePair<(byte CombType, int GroupId), List<int>> group in combGroups)
		{
			byte combType = group.Key.CombType;
			int groupId = group.Key.GroupId;
			if (!combinationRequirements.TryGetValue(combType, out CombinationGroupRequirement? requirement))
			{
				errors.Add($"CombinationType {combType} (groupId={groupId}) is missing combination requirement.");
				continue;
			}

			var actualSorted = group.Value.OrderBy(x => x).ToList();
			var requiredSorted = requirement.RequiredRoleIds.OrderBy(x => x).ToList();
			if (!actualSorted.SequenceEqual(requiredSorted))
			{
				string expected = string.Join(", ", requiredSorted);
				string actual = string.Join(", ", actualSorted);
				errors.Add(
					$"Combination '{requirement.CombinationName}' (groupId={groupId}) requires all members [{expected}], but got [{actual}].");
			}
		}

		return new RoleReservationValidationResult(errors.Count == 0, errors);
	}

	public static RoleReservationValidationResult ValidateCoverage(
		RoleReservationConfig config,
		IReadOnlyCollection<byte> activePlayerIds,
		byte? xionPlayerId)
	{
		var errors = new List<string>();
		var reservedPlayers = new HashSet<byte>();
		for (int i = 0; i < config.Assignments.Count; i++)
		{
			reservedPlayers.Add(config.Assignments[i].PlayerId);
		}

		var activeSet = new HashSet<byte>(activePlayerIds);

		var missingPlayers = new List<byte>();
		foreach (byte playerId in activeSet)
		{
			if (xionPlayerId.HasValue && playerId == xionPlayerId.Value)
			{
				continue;
			}
			if (!reservedPlayers.Contains(playerId))
			{
				missingPlayers.Add(playerId);
			}
		}

		if (missingPlayers.Count > 0)
		{
			missingPlayers.Sort();
			errors.Add($"Role reservation is missing assignment(s) for playerId(s): {string.Join(", ", missingPlayers)}.");
		}

		var unknownPlayers = new List<byte>();
		foreach (byte playerId in reservedPlayers)
		{
			if (!activeSet.Contains(playerId))
			{
				unknownPlayers.Add(playerId);
			}
		}

		if (unknownPlayers.Count > 0)
		{
			unknownPlayers.Sort();
			errors.Add($"Role reservation references unknown playerId(s): {string.Join(", ", unknownPlayers)}.");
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
