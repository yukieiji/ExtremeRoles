using System;
using System.Collections.Generic;

using ExtremeRoles.DebugApi.RoleAssignment;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.RoleAssignment;

public sealed class RoleReservationStoreTests
{
	private static readonly IReadOnlyDictionary<byte, CombinationGroupRequirement> emptyRequirements =
		new Dictionary<byte, CombinationGroupRequirement>();

	[Fact]
	public void Set_ValidConfig_StoresAndReturnsConfig()
	{
		// Arrange
		var store = new RoleReservationStore();
		var config = new RoleReservationConfig(
			ClearAfterAssign: true,
			Assignments: new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = store.Set(config, emptyRequirements);
		RoleReservationConfig? stored = store.Get();
		bool hasReservation = store.HasReservation;

		// Assert
		Assert.True(result.IsValid);
		Assert.NotNull(stored);
		Assert.Single(stored!.Assignments);
		Assert.True(hasReservation);
	}

	[Fact]
	public void Set_InvalidConfig_DoesNotOverwriteExistingReservation()
	{
		// Arrange
		var store = new RoleReservationStore();
		var validConfig = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
			});
		store.Set(validConfig, emptyRequirements);

		var invalidConfig = new RoleReservationConfig(
			false,
			Array.Empty<RoleReservationEntry>());

		// Act
		RoleReservationValidationResult result = store.Set(invalidConfig, emptyRequirements);
		RoleReservationConfig? stored = store.Get();

		// Assert
		Assert.False(result.IsValid);
		Assert.NotNull(stored);
		Assert.Equal(80, stored!.Assignments[0].SoloRoleId);
	}

	[Fact]
	public void Clear_AfterSet_RemovesReservation()
	{
		// Arrange
		var store = new RoleReservationStore();
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
			});
		store.Set(config, emptyRequirements);

		// Act
		store.Clear();
		bool hasReservation = store.HasReservation;
		RoleReservationConfig? stored = store.Get();

		// Assert
		Assert.False(hasReservation);
		Assert.Null(stored);
	}

	[Fact]
	public void Validate_EmptyAssignments_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(false, Array.Empty<RoleReservationEntry>());

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, emptyRequirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("at least one entry"));
	}

	[Fact]
	public void Validate_DuplicatePlayerId_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(1, 80, null, null, null, null, null, false),
				new(1, 81, null, null, null, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, emptyRequirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("Duplicate PlayerId: 1"));
	}

	[Fact]
	public void Validate_NoRoleKindSpecified_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, null, null, null, null, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, emptyRequirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("specify exactly one"));
	}

	[Fact]
	public void Validate_MultipleRoleKindsSpecified_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, 0, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, emptyRequirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("specify exactly one"));
	}

	[Fact]
	public void Validate_CombinationTypeWithoutRoleId_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, null, 4, null, 1, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, emptyRequirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("CombinationRoleId is required"));
	}

	[Fact]
	public void Validate_AnotherRoleIdWithoutCombinationType_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, 81, null, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, emptyRequirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("AnotherRoleId can only be used"));
	}

	[Fact]
	public void Validate_ConstCombinationWithAllMembers_ReturnsValid()
	{
		// Arrange
		var requirements = new Dictionary<byte, CombinationGroupRequirement>
		{
			{ 0, new CombinationGroupRequirement(0, "Avalon", new[] { 60, 61 }) },
		};
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, null, 0, 60, 1, null, null, true),
				new(1, null, 0, 61, 1, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, requirements);

		// Assert
		Assert.True(result.IsValid);
		Assert.Empty(result.Errors);
	}

	[Fact]
	public void Validate_ConstCombinationMissingPartner_ReturnsInvalid()
	{
		// Arrange
		var requirements = new Dictionary<byte, CombinationGroupRequirement>
		{
			{ 0, new CombinationGroupRequirement(0, "Avalon", new[] { 60, 61 }) },
		};
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, null, 0, 60, 1, null, null, true),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, requirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("Avalon") && e.Contains("requires all members"));
	}

	[Fact]
	public void Validate_ConstCombinationDuplicateSameRole_ReturnsInvalid()
	{
		// Arrange
		var requirements = new Dictionary<byte, CombinationGroupRequirement>
		{
			{ 0, new CombinationGroupRequirement(0, "Avalon", new[] { 60, 61 }) },
		};
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, null, 0, 60, 1, null, null, true),
				new(1, null, 0, 60, 1, null, null, true),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, requirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("Avalon"));
	}

	[Fact]
	public void Validate_FlexibleCombinationMultipleGroups_ValidatesEachGroupCount()
	{
		// Arrange
		var requirements = new Dictionary<byte, CombinationGroupRequirement>
		{
			{ 4, new CombinationGroupRequirement(4, "Lover", new[] { 62, 62 }) },
		};
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, null, 4, 62, 1, null, null, false),
				new(1, null, 4, 62, 1, null, null, false),
				new(2, null, 4, 62, 2, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, requirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Single(result.Errors);
		Assert.Contains("groupId=2", result.Errors[0]);
	}

	[Fact]
	public void Validate_MissingCombinationRequirement_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, null, 4, 62, 1, null, null, false),
			});

		// Act
		RoleReservationValidationResult result = RoleReservationStore.Validate(config, emptyRequirements);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("missing combination requirement"));
	}

	[Fact]
	public void ValidateCoverage_AllActivePlayersReserved_ReturnsValid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
				new(1, 122, null, null, null, null, null, true),
			});
		var activePlayers = new byte[] { 0, 1 };

		// Act
		RoleReservationValidationResult result = RoleReservationStore.ValidateCoverage(config, activePlayers, null);

		// Assert
		Assert.True(result.IsValid);
		Assert.Empty(result.Errors);
	}

	[Fact]
	public void ValidateCoverage_MissingActivePlayer_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
			});
		var activePlayers = new byte[] { 0, 1, 2 };

		// Act
		RoleReservationValidationResult result = RoleReservationStore.ValidateCoverage(config, activePlayers, null);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("1, 2"));
	}

	[Fact]
	public void ValidateCoverage_XionPlayerExcludedFromRequired_ReturnsValid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(1, 80, null, null, null, null, null, false),
			});
		var activePlayers = new byte[] { 0, 1 };

		// Act
		RoleReservationValidationResult result = RoleReservationStore.ValidateCoverage(config, activePlayers, 0);

		// Assert
		Assert.True(result.IsValid);
		Assert.Empty(result.Errors);
	}

	[Fact]
	public void ValidateCoverage_UnknownReservedPlayer_ReturnsInvalid()
	{
		// Arrange
		var config = new RoleReservationConfig(
			false,
			new List<RoleReservationEntry>
			{
				new(0, 80, null, null, null, null, null, false),
				new(9, 81, null, null, null, null, null, false),
			});
		var activePlayers = new byte[] { 0 };

		// Act
		RoleReservationValidationResult result = RoleReservationStore.ValidateCoverage(config, activePlayers, null);

		// Assert
		Assert.False(result.IsValid);
		Assert.Contains(result.Errors, e => e.Contains("unknown playerId(s): 9"));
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

	[Fact]
	public void ResolveRequiredVanillaRole_CrewmateTeam_ReturnsCrewmateByte()
	{
		// Arrange
		var entry = new RoleReservationEntry(2, 80, null, null, null, null, null, false);

		// Act
		byte role = RoleReservationStore.ResolveRequiredVanillaRole(entry);

		// Assert
		Assert.Equal((byte)0, role);
	}

	[Fact]
	public void ResolveRequiredVanillaRole_ExplicitVanillaRole_ReturnsVanillaRoleId()
	{
		// Arrange
		var entry = new RoleReservationEntry(2, null, null, null, null, null, 5, true);

		// Act
		byte role = RoleReservationStore.ResolveRequiredVanillaRole(entry);

		// Assert
		Assert.Equal((byte)5, role);
	}
}
