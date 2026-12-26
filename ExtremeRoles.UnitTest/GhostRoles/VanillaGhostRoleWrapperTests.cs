using System;
using System.Collections.Generic;

using AmongUs.GameOptions;
using UnityEngine;
using Xunit;

using ExtremeRoles.GhostRoles;
using ExtremeRoles.Roles.API;

#nullable enable

namespace ExtremeRoles.UnitTest.GhostRoles;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class VanillaGhostRoleWrapperTests : IDisposable
{
	private readonly Roles.RoleTestContext context;

	public VanillaGhostRoleWrapperTests()
	{
		this.context = new Roles.RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Theory]
	[InlineData(RoleTypes.GuardianAngel, ExtremeRoleType.Crewmate, true)]
	[InlineData(RoleTypes.CrewmateGhost, ExtremeRoleType.Crewmate, true)]
	[InlineData(RoleTypes.SpiritGuide, ExtremeRoleType.Crewmate, true)]
	[InlineData(RoleTypes.ImpostorGhost, ExtremeRoleType.Impostor, false)]
	public void Constructor_SetsTeamTaskColorAndName(
		RoleTypes roleType,
		ExtremeRoleType expectedTeam,
		bool expectedHasTask)
	{
		// Arrange & Act
		VanillaGhostRoleWrapper role = new(roleType);
		Color expectedColor = expectedTeam == ExtremeRoleType.Impostor ? Palette.ImpostorRed : Palette.White;

		// Assert
		Assert.Equal(ExtremeGhostRoleId.VanillaRole, role.Id);
		Assert.Equal(roleType.ToString(), role.Name);
		Assert.Equal(expectedTeam, role.Team);
		Assert.Equal(expectedHasTask, role.HasTask);
		Assert.Equal(expectedColor, role.Color);
	}

	[Fact]
	public void GetFullDescription_ReturnsRoleTypeKeyedDescription()
	{
		// Arrange
		VanillaGhostRoleWrapper role = new(RoleTypes.GuardianAngel);

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("GuardianAngelFullDescription", description);
	}

	[Fact]
	public void GetImportantText_ReturnsEmptyString()
	{
		// Arrange
		VanillaGhostRoleWrapper role = new(RoleTypes.CrewmateGhost);

		// Act
		string important = role.GetImportantText();

		// Assert
		Assert.Equal(string.Empty, important);
	}

	[Fact]
	public void GetRoleFilter_ReturnsEmptySet()
	{
		// Arrange
		VanillaGhostRoleWrapper role = new(RoleTypes.ImpostorGhost);

		// Act
		HashSet<ExtremeRoles.Roles.ExtremeRoleId> filter = role.GetRoleFilter();

		// Assert
		Assert.Empty(filter);
	}

	[Fact]
	public void CreateAbility_ThrowsException()
	{
		// Arrange
		VanillaGhostRoleWrapper role = new(RoleTypes.GuardianAngel);

		// Act
		Exception? ex = Record.Exception(() => role.CreateAbility());

		// Assert
		Assert.IsType<Exception>(ex);
	}
}
