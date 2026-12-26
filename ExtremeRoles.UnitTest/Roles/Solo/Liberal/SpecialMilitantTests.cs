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
	public void RoleSpecificInit_AppliesDefaultOptionsAndReturnsSmTag()
	{
		// Arrange
		SpecialMilitant role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Sm", tag);
		Assert.False(role.UseVent);
		Assert.Equal(10, role.KillMoney);
	}

	[Fact]
	public void RoleSpecificInit_AppliesCustomUseVentAndKillMoney()
	{
		// Arrange
		SpecialMilitant role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, SpecialMilitant.SpecialMilitantOption.UseVent, 1);
		this.context.SetOptionSelection(role.Loader, SpecialMilitant.SpecialMilitantOption.KillMoney, 14);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.UseVent);
		Assert.Equal(15, role.KillMoney);
	}
}
