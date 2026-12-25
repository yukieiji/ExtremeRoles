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
public sealed class GlitchTests : IDisposable
{
	private readonly RoleTestContext context;

	public GlitchTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Glitch);
		Glitch role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(1.5f, role.Loader.GetValue<Glitch.Ops, float>(Glitch.Ops.Range));
		Assert.False(role.Loader.GetValue<Glitch.Ops, bool>(Glitch.Ops.EffectOnImpo));
		Assert.False(role.Loader.GetValue<Glitch.Ops, bool>(Glitch.Ops.EffectOnMarlin));
		Assert.Equal(5.0f, role.Loader.GetValue<Glitch.Ops, float>(Glitch.Ops.Delay));
		Assert.Equal(10, role.Loader.GetValue<Glitch.Ops, int>(Glitch.Ops.ActiveTime));
	}

	[Fact]
	public void RoleSpecificInit_RegistersGlitchDummySystem()
	{
		// Arrange
		Glitch role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<GlitchDummySystem>(ExtremeSystemType.GlitchDummySystem, out _);
		Assert.True(exists);
	}

	[Fact]
	public void UseAbility_WhenNoTargetConsole_ReturnsFalse()
	{
		// Arrange
		Glitch role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}
}
