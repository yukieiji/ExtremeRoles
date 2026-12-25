using System;

using AmongUs.GameOptions;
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
	public void Constructor_SetsTeamTaskAndMetadata(
		RoleTypes roleType,
		ExtremeRoleType expectedTeam,
		bool expectedHasTask)
	{
		// Arrange & Act
		VanillaGhostRoleWrapper role = new(roleType);

		// Assert
		Assert.Equal(ExtremeGhostRoleId.VanillaRole, role.Id);
		Assert.Equal(roleType.ToString(), role.Name);
		Assert.Equal(expectedTeam, role.Team);
		Assert.Equal(expectedHasTask, role.HasTask);
		Assert.Equal(string.Empty, role.GetImportantText());
		Assert.Equal($"{roleType}FullDescription", role.GetFullDescription());
		Assert.Empty(role.GetRoleFilter());
	}
}
