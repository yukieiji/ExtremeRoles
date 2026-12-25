using System;

using Xunit;

using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SpecialMilitantTests : IDisposable
{
	private readonly RoleTestContext context;

	public SpecialMilitantTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_ConfiguresUseVentKillMoneyAndTag()
	{
		// Arrange
		SpecialMilitant role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, SpecialMilitant.SpecialMilitantOption.UseVent, 1);

		// Act
		role.Initialize();
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Sm", tag);
		Assert.True(role.UseVent);
		Assert.Equal(10, role.KillMoney);
	}
}
