using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TraitorTests : IDisposable
{
	private readonly RoleTestContext context;

	public TraitorTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void TraitorManager_CreateOption_RegistersTraitorRole()
	{
		// Arrange
		TraitorManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Traitor, manager.BaseRole.Core.Id);
	}
}
