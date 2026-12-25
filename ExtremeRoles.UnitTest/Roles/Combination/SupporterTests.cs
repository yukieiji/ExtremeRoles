using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SupporterTests : IDisposable
{
	private readonly RoleTestContext context;

	public SupporterTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void SupporterManager_CreateOption_RegistersSupporterRole()
	{
		// Arrange
		SupporterManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Supporter, manager.BaseRole.Core.Id);
	}
}
