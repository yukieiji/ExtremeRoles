using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Barter;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BarterTests : IDisposable
{
	private readonly RoleTestContext context;

	public BarterTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void BarterManager_CreateOption_RegistersExpectedRole()
	{
		// Arrange
		BarterManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Barter, manager.BaseRole.Core.Id);
	}
}
