using System;

using Xunit;

using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class RaiderTests : IDisposable
{
	private readonly RoleTestContext context;

	public RaiderTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Raider);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Raider);
		Raider role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(25, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityActiveTime));
		Assert.True(role.Loader.GetValue<Raider.Option, bool>(Raider.Option.IsOpenLimit));
		Assert.True(role.Loader.GetValue<Raider.Option, bool>(Raider.Option.IsHidePlayerOnOpen));
		Assert.Equal(5, role.Loader.GetValue<Raider.Option, int>(Raider.Option.BombNum));
	}

	[Fact]
	public void RoleSpecificInit_RegistersRaiderBombSystem()
	{
		// Arrange
		Raider role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<RaiderBombSystem>(ExtremeSystemType.RaiderBomb, out _);
		Assert.True(exists);
	}

	[Fact]
	public void UseAbility_BeforeInitialize_ReturnsFalse()
	{
		// Arrange
		Raider role = new();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityUse_WhenCanMove_ReturnsTrue()
	{
		// Arrange
		Raider role = createInitializedRaider(openLimit: true, hidePlayerOnOpen: true);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenCannotMove_ReturnsFalse()
	{
		// Arrange
		Raider role = createInitializedRaider(openLimit: true, hidePlayerOnOpen: true);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void CreateAbility_WhenOpenLimitEnabled_CreatesCountBehaviorButton()
	{
		// Arrange
		Raider role = createInitializedRaider(openLimit: true, hidePlayerOnOpen: true);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.IsAssignableFrom<ICountBehavior>(role.Button!.Behavior);
	}

	[Fact]
	public void CreateAbility_WhenOpenLimitDisabled_CreatesReusableButton()
	{
		// Arrange
		Raider role = createInitializedRaider(openLimit: false, hidePlayerOnOpen: false);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.IsType<ReusableBehavior>(role.Button!.Behavior);
	}

	[Fact]
	public void RoleAbilityInit_WhenOpenLimitEnabled_SetsConfiguredLimitNum()
	{
		// Arrange
		Raider role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Raider.Option.IsOpenLimit, 1);
		this.context.SetOptionSelection(role.Loader, Raider.Option.LimitNum, 6);
		role.Initialize();
		role.CreateAbility();
		int expectedLimit = role.Loader.GetValue<Raider.Option, int>(Raider.Option.LimitNum);

		// Act
		role.RoleAbilityInit();

		// Assert
		ICountBehavior countBehavior = Assert.IsAssignableFrom<ICountBehavior>(role.Button!.Behavior);
		Assert.Equal(expectedLimit, countBehavior.AbilityCount);
	}

	[Fact]
	public void RoleAbilityInit_WithoutButton_LeavesButtonNull()
	{
		// Arrange
		Raider role = new();

		// Act
		role.RoleAbilityInit();

		// Assert
		Assert.Null(role.Button);
	}

	private Raider createInitializedRaider(bool openLimit, bool hidePlayerOnOpen)
	{
		Raider role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Raider.Option.IsOpenLimit, openLimit ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Raider.Option.IsHidePlayerOnOpen, hidePlayerOnOpen ? 1 : 0);
		role.Initialize();
		return role;
	}
}
