using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ScavengerTests : IDisposable
{
	private readonly RoleTestContext context;

	public ScavengerTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedCategory()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Scavenger);
		Scavenger role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
	}

	[Fact]
	public void IsSameTeam_AndRoleProperties_AreConfiguredAsImpostor()
	{
		// Arrange
		Scavenger role = new();

		// Act
		ExtremeRoleId id = role.Core.Id;
		ExtremeRoleType team = role.Core.Team;

		// Assert
		Assert.Equal(ExtremeRoleId.Scavenger, id);
		Assert.Equal(ExtremeRoleType.Impostor, team);
	}
}
