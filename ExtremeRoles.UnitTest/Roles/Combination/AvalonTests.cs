using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Avalon;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AvalonTests : IDisposable
{
	private readonly RoleTestContext context;

	public AvalonTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void AvalonRole_CreateOption_ContainsAssassinAndMarlin()
	{
		// Arrange
		AvalonRole manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Assassin);
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Marlin);
	}

	[Fact]
	public void AssassinStatusModel_AndMarlin_HaveExpectedIds()
	{
		// Arrange & Act
		Assassin assassin = new();
		Marlin marlin = new();

		// Assert
		Assert.Equal(ExtremeRoleId.Assassin, assassin.Core.Id);
		Assert.Equal(ExtremeRoleId.Marlin, marlin.Core.Id);
	}
}
