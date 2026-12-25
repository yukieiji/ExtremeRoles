using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class KidsTests : IDisposable
{
	private readonly RoleTestContext context;

	public KidsTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void Kids_CreateOption_ContainsDelinquentRole()
	{
		// Arrange
		Kids manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Delinquent);
	}
}
