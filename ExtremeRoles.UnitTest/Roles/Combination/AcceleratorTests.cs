using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AcceleratorTests : IDisposable
{
	private readonly RoleTestContext context;

	public AcceleratorTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void AcceleratorManager_CreateOption_RegistersExpectedRole()
	{
		// Arrange
		AcceleratorManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Accelerator, manager.BaseRole.Core.Id);
	}
}
