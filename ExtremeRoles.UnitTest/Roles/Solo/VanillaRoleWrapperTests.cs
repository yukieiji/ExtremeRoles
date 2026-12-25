using System;

using AmongUs.GameOptions;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class VanillaRoleWrapperTests : IDisposable
{
	private readonly RoleTestContext context;

	public VanillaRoleWrapperTests()
	{
		this.context = new RoleTestContext();
		ExtremeGameModeManager.Create(GameModes.Normal);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Theory]
	[InlineData(RoleTypes.Crewmate, ExtremeRoleType.Crewmate, false, false)]
	[InlineData(RoleTypes.Engineer, ExtremeRoleType.Crewmate, false, true)]
	[InlineData(RoleTypes.Impostor, ExtremeRoleType.Impostor, true, true)]
	public void Constructor_SetsTeamKillAndVentProperties(
		RoleTypes vanillaId,
		ExtremeRoleType expectedTeam,
		bool expectedCanKill,
		bool expectedUseVent)
	{
		// Arrange & Act
		VanillaRoleWrapper role = new(vanillaId);

		// Assert
		Assert.Equal(ExtremeRoleId.VanillaRole, role.Core.Id);
		Assert.Equal(vanillaId, role.VanilaRoleId);
		Assert.Equal(expectedTeam, role.Core.Team);
		Assert.Equal(expectedCanKill, role.CanKill);
		Assert.Equal(expectedUseVent, role.UseVent);
	}
}
