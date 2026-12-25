using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SpecialDoveTests : IDisposable
{
	private readonly RoleTestContext context;

	public SpecialDoveTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_ConfiguresUseVentAndTag()
	{
		// Arrange
		SpecialDove role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, SpecialDove.SpecialDoveOption.UseVent, 1);

		// Act
		role.Initialize();
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Sd", tag);
		Assert.True(role.UseVent);
		Assert.Equal(5, role.Loader.GetValue<SpecialDove.SpecialDoveOption, int>(SpecialDove.SpecialDoveOption.TaskCompletedMoney));
	}
}
