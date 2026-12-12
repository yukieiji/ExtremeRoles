using System.Collections.Generic;

namespace ExtremeRoles.DebugApi.RoleAssignment;

#nullable enable

public enum ReservedRoleKind
{
	Solo = 0,
	Combination = 1,
	Vanilla = 2,
}

public readonly record struct RoleReservationEntry(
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

public sealed record RoleReservationConfig(
	bool ClearAfterAssign,
	bool FillRestWithVanilla,
	IReadOnlyList<RoleReservationEntry> Assignments);

public sealed record RoleReservationValidationResult(
	bool IsValid,
	IReadOnlyList<string> Errors);

public readonly record struct RoleAssignRecord(
	byte PlayerId,
	bool IsCombination,
	int RoleId,
	int ControlId,
	byte CombTypeId,
	byte AmongUsRoleId);
