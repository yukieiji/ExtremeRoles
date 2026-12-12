using System.Collections.Generic;
using System.Linq;

namespace ExtremeRoles.DebugApi.RoleAssignment;

#nullable enable

public static class RoleReservationMerger
{
	public static IReadOnlyList<RoleAssignRecord> Merge(
		IReadOnlyList<RoleAssignRecord> baseAssignments,
		RoleReservationConfig config,
		IReadOnlyDictionary<byte, byte> playerVanillaRoles)
	{
		var reservedByPlayer = config.Assignments.ToDictionary(x => x.PlayerId);
		var result = new List<RoleAssignRecord>();

		int nextControlId = baseAssignments.Count == 0
			? 0
			: baseAssignments.Max(x => x.ControlId) + 1;

		if (!config.FillRestWithVanilla)
		{
			foreach (RoleAssignRecord record in baseAssignments)
			{
				if (!reservedByPlayer.ContainsKey(record.PlayerId))
				{
					result.Add(record);
				}
			}
		}
		else
		{
			foreach (var (playerId, vanillaRole) in playerVanillaRoles)
			{
				if (!reservedByPlayer.ContainsKey(playerId))
				{
					result.Add(new RoleAssignRecord(
						playerId,
						false,
						vanillaRole,
						nextControlId++,
						0,
						0));
				}
			}
		}

		var combControlIds = new Dictionary<(byte CombType, int GroupId), int>();

		foreach (RoleReservationEntry entry in config.Assignments)
		{
			switch (entry.Kind)
			{
				case ReservedRoleKind.Solo:
					result.Add(new RoleAssignRecord(
						entry.PlayerId,
						false,
						entry.SoloRoleId!.Value,
						nextControlId++,
						0,
						0));
					break;

				case ReservedRoleKind.Combination:
					byte combType = entry.CombinationType!.Value;
					int groupId = entry.GroupId ?? 0;
					var groupKey = (combType, groupId);
					if (!combControlIds.TryGetValue(groupKey, out int combControlId))
					{
						combControlId = nextControlId++;
						combControlIds.Add(groupKey, combControlId);
					}

					byte vanillaRole = playerVanillaRoles.TryGetValue(entry.PlayerId, out byte foundRole)
						? foundRole
						: RoleReservationStore.ResolveRequiredVanillaRole(entry);

					result.Add(new RoleAssignRecord(
						entry.PlayerId,
						true,
						entry.CombinationRoleId!.Value,
						combControlId,
						combType,
						vanillaRole));

					if (entry.AnotherRoleId.HasValue)
					{
						result.Add(new RoleAssignRecord(
							entry.PlayerId,
							false,
							entry.AnotherRoleId.Value,
							nextControlId++,
							0,
							0));
					}
					break;

				case ReservedRoleKind.Vanilla:
					result.Add(new RoleAssignRecord(
						entry.PlayerId,
						false,
						entry.VanillaRoleId!.Value,
						nextControlId++,
						0,
						0));
					break;
			}
		}

		return result;
	}
}
