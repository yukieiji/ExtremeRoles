using System;

using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class UmbrerTests : IDisposable
{
	private readonly RoleTestContext context;

	public UmbrerTests()
	{
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Umbrer);
		Umbrer role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1.0f, role.Loader.GetValue<Umbrer.UmbrerOption, float>(Umbrer.UmbrerOption.Range), 2);
		Assert.Equal(3.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime), 1);
		Assert.Equal(3.5f, role.Loader.GetValue<Umbrer.UmbrerOption, float>(Umbrer.UmbrerOption.UpgradeVirusTime), 1);
		Assert.Equal(1.4f, role.Loader.GetValue<Umbrer.UmbrerOption, float>(Umbrer.UmbrerOption.InfectRange), 2);
		Assert.Equal(10.0f, role.Loader.GetValue<Umbrer.UmbrerOption, float>(Umbrer.UmbrerOption.KeepUpgradedVirus), 1);
	}

	[Fact]
	public void IsSameTeam_WhenDifferentControlId_ReturnsFalseByDefault()
	{
		// Arrange
		Umbrer role1 = new();
		role1.SetControlId(1);
		Umbrer role2 = new();
		role2.SetControlId(2);

		// Act
		bool same = role1.IsSameTeam(role2);

		// Assert
		Assert.False(same);
	}

	[Fact]
	public void IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		Umbrer role1 = new();
		role1.SetControlId(1);
		Umbrer role2 = new();
		role2.SetControlId(1);

		// Act
		bool same = role1.IsSameTeam(role2);

		// Assert
		Assert.True(same);
	}
}
