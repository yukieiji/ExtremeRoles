using System;

using Microsoft.Extensions.DependencyInjection;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MilitantTests : IDisposable
{
	private readonly RoleTestContext context;

	public MilitantTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GetRoleTag_ReturnsMi()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		Militant role = new(option);

		// Act
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Mi", tag);
	}
}
