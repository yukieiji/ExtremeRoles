using System.Collections.Generic;
using System.Linq;

using ExtremeRoles.DebugApi.RoleAssignment;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.RoleAssignment;

public sealed class RoleReservationMergerTests
{
	[Fact]
	public void Build_CombinationWithSharedGroupAndAnotherRole_SharesControlIdAndAppendsAnother()
	{
		// Arrange
		var config = new RoleReservationConfig(
			ClearAfterAssign: true,
			Assignments: new List<RoleReservationEntry>
			{
				new(0, null, 4, 62, 10, 81, null, false),
				new(1, null, 4, 62, 10, null, null, false),
				new(2, null, null, null, null, null, 1, true),
			});
		var vanillaRoles = new Dictionary<byte, byte>
		{
			{ 0, 0 },
			{ 1, 0 },
			{ 2, 1 },
		};

		// Act
		RoleReservationBuildResult buildResult = RoleReservationMerger.Build(
			config,
			vanillaRoles,
			null,
			213);

		// Assert
		Assert.Equal(4, buildResult.Records.Count);
		Assert.Empty(buildResult.FallbackPlayerIds);

		RoleAssignRecord p0Comb = buildResult.Records.Single(x => x.PlayerId == 0 && x.IsCombination);
		RoleAssignRecord p1Comb = buildResult.Records.Single(x => x.PlayerId == 1 && x.IsCombination);
		RoleAssignRecord p0Another = buildResult.Records.Single(x => x.PlayerId == 0 && !x.IsCombination);
		RoleAssignRecord p2Vanilla = buildResult.Records.Single(x => x.PlayerId == 2);

		Assert.Equal(p0Comb.ControlId, p1Comb.ControlId);
		Assert.Equal(62, p0Comb.RoleId);
		Assert.Equal(4, p0Comb.CombTypeId);
		Assert.Equal(81, p0Another.RoleId);
		Assert.Equal(1, p2Vanilla.RoleId);
	}

	[Fact]
	public void Build_SoloAndNullGroupCombination_AssignsDistinctControlIds()
	{
		// Arrange
		var config = new RoleReservationConfig(
			ClearAfterAssign: false,
			Assignments: new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
				new(1, null, 4, 62, null, null, null, false),
			});
		var vanillaRoles = new Dictionary<byte, byte>
		{
			{ 0, 0 },
		};

		// Act
		RoleReservationBuildResult buildResult = RoleReservationMerger.Build(
			config,
			vanillaRoles,
			null,
			213);

		// Assert
		Assert.Equal(2, buildResult.Records.Count);
		RoleAssignRecord solo = buildResult.Records.Single(x => x.PlayerId == 0);
		RoleAssignRecord comb = buildResult.Records.Single(x => x.PlayerId == 1);

		Assert.False(solo.IsCombination);
		Assert.Equal(80, solo.RoleId);
		Assert.True(comb.IsCombination);
		Assert.Equal(0, comb.AmongUsRoleId);
		Assert.NotEqual(solo.ControlId, comb.ControlId);
	}

	[Fact]
	public void Build_WithXionUnreserved_PrependsXionAndDoesNotFallbackXion()
	{
		// Arrange
		var config = new RoleReservationConfig(
			ClearAfterAssign: true,
			Assignments: new List<RoleReservationEntry>
			{
				new(1, 80, null, null, null, null, null, false),
			});
		var vanillaRoles = new Dictionary<byte, byte>
		{
			{ 0, 0 },
			{ 1, 0 },
		};

		// Act
		RoleReservationBuildResult buildResult = RoleReservationMerger.Build(
			config,
			vanillaRoles,
			0,
			213);

		// Assert
		Assert.Equal(2, buildResult.Records.Count);
		Assert.Empty(buildResult.FallbackPlayerIds);
		Assert.Equal((byte)0, buildResult.Records[0].PlayerId);
		Assert.Equal(213, buildResult.Records[0].RoleId);
		Assert.Equal((byte)1, buildResult.Records[1].PlayerId);
		Assert.Equal(80, buildResult.Records[1].RoleId);
	}

	[Fact]
	public void Build_WithUnreservedPlayer_FallsBackToVanillaAndReportsFallbackId()
	{
		// Arrange
		var config = new RoleReservationConfig(
			ClearAfterAssign: true,
			Assignments: new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
			});
		var vanillaRoles = new Dictionary<byte, byte>
		{
			{ 0, 0 },
			{ 1, 5 },
		};

		// Act
		RoleReservationBuildResult buildResult = RoleReservationMerger.Build(
			config,
			vanillaRoles,
			null,
			213);

		// Assert
		Assert.Equal(2, buildResult.Records.Count);
		Assert.Single(buildResult.FallbackPlayerIds);
		Assert.Equal((byte)1, buildResult.FallbackPlayerIds[0]);

		RoleAssignRecord fallback = buildResult.Records.Single(x => x.PlayerId == 1);
		Assert.False(fallback.IsCombination);
		Assert.Equal(5, fallback.RoleId);
	}
}
