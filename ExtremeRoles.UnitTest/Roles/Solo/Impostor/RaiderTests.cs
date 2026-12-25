using System;

using Xunit;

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
	public void IsAbilityUse_ReturnsExpectedValueByCommonUse()
	{
		// Arrange
		Raider role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}
}
