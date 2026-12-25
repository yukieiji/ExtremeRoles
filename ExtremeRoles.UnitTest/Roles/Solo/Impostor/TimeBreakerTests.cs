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
public sealed class TimeBreakerTests : IDisposable
{
	private readonly RoleTestContext context;

	public TimeBreakerTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.TimeBreaker);
		TimeBreaker role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(10.0f, role.Loader.GetValue<TimeBreaker.Opt, float>(TimeBreaker.Opt.ActiveTime), 1);
		Assert.True(role.Loader.GetValue<TimeBreaker.Opt, bool>(TimeBreaker.Opt.EffectImp));
		Assert.False(role.Loader.GetValue<TimeBreaker.Opt, bool>(TimeBreaker.Opt.EffectMarlin));
		Assert.True(role.Loader.GetValue<TimeBreaker.Opt, bool>(TimeBreaker.Opt.IsActiveScreen));
	}

	[Fact]
	public void RoleSpecificInit_RegistersTimeBreakerTimeBreakSystem()
	{
		// Arrange
		TimeBreaker role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<TimeBreakerTimeBreakSystem>(
			ExtremeSystemType.TimeBreakerTimeBreakSystem, out _);
		Assert.True(exists);
	}

	[Fact]
	public void IsAbilityUse_ReturnsExpectedValueByCommonUse()
	{
		// Arrange
		TimeBreaker role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}
}
