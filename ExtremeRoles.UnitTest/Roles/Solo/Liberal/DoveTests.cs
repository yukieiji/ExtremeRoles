using System;

using Microsoft.Extensions.DependencyInjection;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class DoveTests : IDisposable
{
	private readonly RoleTestContext context;

	public DoveTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GetRoleTag_ReturnsDo()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		Dove role = new(new DoveCommonAbilityHandler(option), option);

		// Act
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Do", tag);
	}
}
