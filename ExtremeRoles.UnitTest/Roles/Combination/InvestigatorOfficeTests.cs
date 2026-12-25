using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.InvestigatorOffice;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class InvestigatorOfficeTests : IDisposable
{
	private readonly RoleTestContext context;

	public InvestigatorOfficeTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void InvestigatorOfficeManager_CreateOption_ContainsAllOfficeRoles()
	{
		// Arrange
		InvestigatorOfficeManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Investigator);
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Assistant);
		Assert.NotNull(manager.Loader);
	}
}
