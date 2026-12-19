using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.RoleAssignment;

#nullable enable

internal enum ReservedRoleKind
{
	Solo = 0,
	Combination = 1,
	Vanilla = 2,
}

internal readonly record struct RoleReservationEntry(
	byte PlayerId,
	int? SoloRoleId,
	byte? CombinationType,
	int? CombinationRoleId,
	int? GroupId,
	int? AnotherRoleId,
	byte? VanillaRoleId,
	bool IsImpostorTeam)
{
	public ReservedRoleKind Kind
	{
		get
		{
			if (this.SoloRoleId.HasValue)
			{
				return ReservedRoleKind.Solo;
			}
			if (this.CombinationType.HasValue)
			{
				return ReservedRoleKind.Combination;
			}
			return ReservedRoleKind.Vanilla;
		}
	}
}

internal sealed record RoleReservationConfig(
	bool ClearAfterAssign,
	IReadOnlyList<RoleReservationEntry> Assignments);

internal sealed record CombinationGroupRequirement(
	byte CombinationType,
	string CombinationName,
	IReadOnlyList<int> RequiredRoleIds);

internal sealed record RoleReservationValidationResult(
	bool IsValid,
	IReadOnlyList<string> Errors);

internal readonly record struct RoleAssignRecord(
	byte PlayerId,
	bool IsCombination,
	int RoleId,
	int ControlId,
	byte CombTypeId,
	byte AmongUsRoleId);

internal sealed record RoleReservationBuildResult(
	IReadOnlyList<RoleAssignRecord> Records,
	IReadOnlyList<byte> FallbackPlayerIds);
