using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class EaterTests : IDisposable
{
	private readonly RoleTestContext context;

	public EaterTests()
	{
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Eater);
		Eater role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Eater.EaterOption, bool>(Eater.EaterOption.CanUseVent));
		Assert.Equal(5, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(1.0f, role.Loader.GetValue<Eater.EaterOption, float>(Eater.EaterOption.EatRange), 2);
		Assert.False(role.Loader.GetValue<Eater.EaterOption, bool>(Eater.EaterOption.IsResetCoolTimeWhenMeeting));
		Assert.True(role.Loader.GetValue<Eater.EaterOption, bool>(Eater.EaterOption.IsShowArrowForDeadBody));
	}

	[Fact]
	public void IsAbilityUse_WhenButtonOrModeFactoryNull_ReturnsFalse()
	{
		// Arrange
		Eater role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityCheck_WhenNoTargets_ReturnsFalse()
	{
		// Arrange
		Eater role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		bool result = role.IsAbilityCheck();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenNoTarget_ReturnsTrue()
	{
		// Arrange
		Eater role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
	}
}
