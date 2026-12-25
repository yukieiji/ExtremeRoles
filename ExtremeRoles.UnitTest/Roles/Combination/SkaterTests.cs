using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SkaterTests : IDisposable
{
	private readonly RoleTestContext context;

	public SkaterTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void SkaterManager_CreateOption_RegistersSkaterRole()
	{
		// Arrange
		SkaterManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Skater, manager.BaseRole.Core.Id);
	}
}
