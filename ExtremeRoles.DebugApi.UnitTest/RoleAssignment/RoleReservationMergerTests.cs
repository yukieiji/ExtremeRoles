using System.Collections.Generic;
using System.Linq;

using ExtremeRoles.DebugApi.RoleAssignment;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.RoleAssignment;

public sealed class RoleReservationMergerTests
{
	[Fact]
	public void Merge_CombinationWithSharedGroupAndAnotherRole_SharesControlIdAndAppendsAnother()
	{
		// Arrange
		var baseAssignments = new List<RoleAssignRecord>
		{
			new(0, false, 80, 0, 0, 0),
			new(1, false, 81, 1, 0, 0),
			new(2, false, 82, 2, 0, 0),
		};
		var config = new RoleReservationConfig(
			ClearAfterAssign: true,
			FillRestWithVanilla: true,
			Assignments: new List<RoleReservationEntry>
			{
				new(0, null, 4, 62, 10, 80, null, false),
				new(1, null, 4, 62, 10, null, null, false),
			});
		var vanillaRoles = new Dictionary<byte, byte>
		{
			{ 0, 0 },
			{ 1, 0 },
			{ 2, 1 },
		};

		// Act
		IReadOnlyList<RoleAssignRecord> merged = RoleReservationMerger.Merge(
			baseAssignments,
			config,
			vanillaRoles);

		// Assert
		RoleAssignRecord p0Comb = merged.First(x => x.PlayerId == 0 && x.IsCombination);
		RoleAssignRecord p1Comb = merged.First(x => x.PlayerId == 1 && x.IsCombination);
		RoleAssignRecord p0Another = merged.First(x => x.PlayerId == 0 && !x.IsCombination);
		RoleAssignRecord p2Vanilla = merged.First(x => x.PlayerId == 2);

		Assert.Equal(p0Comb.ControlId, p1Comb.ControlId);
		Assert.Equal(80, p0Another.RoleId);
		Assert.Equal(1, p2Vanilla.RoleId);
	}
}
