using System.Collections.Generic;

using ExtremeRoles.DebugApi.RoleAssignment;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.RoleAssignment;

public sealed class RoleReservationStoreTests
{
	[Fact]
	public void Set_ValidConfig_StoresAndReturnsConfig()
	{
		// Arrange
		var store = new RoleReservationStore();
		var config = new RoleReservationConfig(
			ClearAfterAssign: true,
			FillRestWithVanilla: false,
			Assignments: new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = store.Set(config);
		RoleReservationConfig? stored = store.Get();

		// Assert
		Assert.True(result.IsValid);
		Assert.NotNull(stored);
		Assert.Single(stored!.Assignments);
	}

	[Fact]
	public void Validate_DuplicatePlayerId_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			false,
			new List<RoleReservationEntry>
			{
				new(1, 80, null, null, null, null, null, false),
				new(1, 81, null, null, null, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("Duplicate PlayerId: 1"));
	}

	[Fact]
	public void ResolveRequiredVanillaRole_ImpostorTeam_ReturnsImpostorByte()
	{
		// Arrange
		var entry = new RoleReservationEntry(2, 122, null, null, null, null, null, true);

		// Act
		byte role = RoleReservationStore.ResolveRequiredVanillaRole(entry);

		// Assert
		Assert.Equal((byte)1, role);
	}
}
