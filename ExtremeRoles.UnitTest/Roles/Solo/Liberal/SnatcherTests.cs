using System;

using Xunit;

using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SnatcherTests : IDisposable
{
	private readonly RoleTestContext context;

	public SnatcherTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GetRoleTag_ReturnsSnAndInitializesHandler()
	{
		// Arrange
		Snatcher role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Sn", tag);
	}
}
