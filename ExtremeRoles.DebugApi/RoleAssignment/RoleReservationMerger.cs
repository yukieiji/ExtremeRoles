using System.Collections.Generic;
using System.Linq;

namespace ExtremeRoles.DebugApi.RoleAssignment;

#nullable enable

internal static class RoleReservationMerger
{
	public static RoleReservationBuildResult Build(
		RoleReservationConfig config,
		IReadOnlyDictionary<byte, byte> playerVanillaRoles,
		byte? xionPlayerId,
		int xionRoleId)
	{
		var reservedByPlayer = config.Assignments.ToDictionary(x => x.PlayerId);
		var result = new List<RoleAssignRecord>();
		var fallbackPlayerIds = new List<byte>();

		int nextControlId = 0;

		if (xionPlayerId.HasValue && !reservedByPlayer.ContainsKey(xionPlayerId.Value))
		{
			result.Add(new RoleAssignRecord(
				xionPlayerId.Value,
				false,
				xionRoleId,
				nextControlId++,
				0,
				0));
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

		foreach (KeyValuePair<byte, byte> pair in playerVanillaRoles)
		{
			if (reservedByPlayer.ContainsKey(pair.Key))
			{
				continue;
			}
			if (xionPlayerId.HasValue && pair.Key == xionPlayerId.Value)
			{
				continue;
			}

			fallbackPlayerIds.Add(pair.Key);
			result.Add(new RoleAssignRecord(
				pair.Key,
				false,
				pair.Value,
				nextControlId++,
				0,
				0));
		}

		return new RoleReservationBuildResult(result, fallbackPlayerIds);
	}
}
