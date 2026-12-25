using System;

using Moq;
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
public sealed class TeroristTests : IDisposable
{
	private readonly RoleTestContext context;

	public TeroristTests()
	{
		this.context = new RoleTestContext();
		this.context.SetShipStatus(null);
		this.context.AddCachedAudio(ExtremeRoles.Helper.Sound.Type.TeroristSabotageAnnounce);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Terorist);
		Terorist role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(5, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.False(role.Loader.GetValue<Terorist.TeroristOption, bool>(Terorist.TeroristOption.CanActiveOtherSabotage));
		Assert.Equal(45.0f, role.Loader.GetValue<Terorist.TeroristOption, float>(Terorist.TeroristOption.ExplosionTime), 1);
		Assert.Equal(3, role.Loader.GetValue<Terorist.TeroristOption, int>(Terorist.TeroristOption.BombNum));
	}

	[Fact]
	public void RoleSpecificInit_RegistersTeroristTeroSabotageSystem()
	{
		// Arrange
		Terorist role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<TeroristTeroSabotageSystem>(
			TeroristTeroSabotageSystem.SystemType, out _);
		Assert.True(exists);
	}

	[Fact]
	public void IsAbilityUse_WhenSaboSystemNull_ReturnsFalse()
	{
		// Arrange
		Terorist role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}
}
