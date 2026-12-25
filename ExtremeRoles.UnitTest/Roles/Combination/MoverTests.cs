using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MoverTests : IDisposable
{
	private readonly RoleTestContext context;

	public MoverTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void MoverManager_CreateOption_RegistersMoverRole()
	{
		// Arrange
		MoverManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Mover, manager.BaseRole.Core.Id);
	}
}
