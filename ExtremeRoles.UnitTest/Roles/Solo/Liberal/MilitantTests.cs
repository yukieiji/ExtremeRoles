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
	public void Constructor_AppliesOtherKillRangeAndKillCoolOptions()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantHasOtherKillRange, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantHasOtherKillCool, 1);
		Militant role = new(option);
		role.CreateRoleAllOption();

		// Act
		bool hasOtherRange = role.HasOtherKillRange;
		bool hasOtherCool = role.HasOtherKillCool;
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Mi", tag);
		Assert.True(hasOtherRange);
		Assert.True(hasOtherCool);
	}

	[Fact]
	public void Constructor_WhenKillOverridesDisabled_LeavesFlagsFalse()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantHasOtherKillRange, 0);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.MilitantHasOtherKillCool, 0);
		Militant role = new(option);

		// Act
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Mi", tag);
		Assert.False(role.HasOtherKillRange);
		Assert.False(role.HasOtherKillCool);
	}
}
