using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.HeroAcademia;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HeroAcademiaTests : IDisposable
{
	private readonly RoleTestContext context;

	public HeroAcademiaTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void HeroAcademiaRole_CreateOption_ContainsHeroVillainAndVigilante()
	{
		// Arrange
		HeroAcademiaRole manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Hero);
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Villain);
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Vigilante);
	}
}
