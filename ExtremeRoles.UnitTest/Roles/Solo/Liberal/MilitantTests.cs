using System;

using Microsoft.Extensions.DependencyInjection;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MilitantTests : IDisposable
{
	private readonly RoleTestContext context;

	public MilitantTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GetRoleTag_ReturnsMi()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		Militant role = new(option);

		// Act
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Mi", tag);
	}

	[Fact]
	public void Constructor_WhenKillOverridesEnabled_AppliesKillRangeAndKillCoolValues()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantHasOtherKillRange, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantKillRange, 2);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantHasOtherKillCool, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantKillCool, 10);
		int expectedRange = option.GetValue<LiberalGlobalSetting, int>(LiberalGlobalSetting.MilitantKillRange);
		float expectedCool = option.GetValue<LiberalGlobalSetting, float>(LiberalGlobalSetting.MilitantKillCool);

		// Act
		Militant role = new(option);

		// Assert
		Assert.True(role.HasOtherKillRange);
		Assert.Equal(expectedRange, role.KillRange);
		Assert.True(role.HasOtherKillCool);
		Assert.Equal(expectedCool, role.KillCoolTime, 3);
	}

	[Fact]
	public void Constructor_WhenKillOverridesDisabled_LeavesFlagsFalse()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantHasOtherKillRange, 0);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantHasOtherKillCool, 0);

		// Act
		Militant role = new(option);

		// Assert
		Assert.False(role.HasOtherKillRange);
		Assert.False(role.HasOtherKillCool);
		Assert.False(role.IsApplyEnvironmentVision);
	}

	[Fact]
	public void Constructor_OverridesUseVentAndVisionFromLiberalOptions()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.UseVent, 0);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LiberalVison, 8);
		float expectedVision = option.GetValue<LiberalGlobalSetting, float>(LiberalGlobalSetting.LiberalVison);

		// Act
		Militant role = new(option);

		// Assert
		Assert.False(role.UseVent);
		Assert.Equal(expectedVision, role.Vision, 3);
	}
}
