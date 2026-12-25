using System;

using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Guesser;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class GuesserTests : IDisposable
{
	private readonly RoleTestContext context;

	public GuesserTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GuesserManager_CreateOption_RegistersGuesserRole()
	{
		// Arrange
		GuesserManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Guesser, manager.BaseRole.Core.Id);
	}
}
