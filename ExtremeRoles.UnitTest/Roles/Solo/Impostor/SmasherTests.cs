using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SmasherTests : IDisposable
{
	private readonly RoleTestContext context;

	public SmasherTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Smasher);
		Smasher role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(4.0f, role.Loader.GetValue<Smasher.SmasherOption, float>(Smasher.SmasherOption.SmashPenaltyKillCool), 2);
	}

	[Fact]
	public void UseAbility_WhenKillerCannotMove_ReturnsFalse()
	{
		// Arrange
		Smasher role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenKillerIsDead_ReturnsFalse()
	{
		// Arrange
		Smasher role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerInfoMock.SetupGet(d => d.IsDead).Returns(true);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}
}
