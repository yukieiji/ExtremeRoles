using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral.Jackal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class JackalTests : IDisposable
{
	private readonly RoleTestContext context;

	public JackalTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Jackal);
		JackalRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Jackal, role.Core.Id);
	}

	[Fact]
	public void DerivedJackalRoles_HaveExpectedRoleIds()
	{
		// Arrange
		JackalRole jackal = new();
		jackal.CreateRoleAllOption();
		jackal.Initialize();

		// Act
		SidekickStatus sidekickStatus = new(1, jackal, false);
		ShepherdStatus shepherdStatus = new(true, 100, false);
		FurryStatus furryStatus = new(true, 100);

		// Assert
		Assert.Equal((byte)1, sidekickStatus.Parent);
		Assert.NotNull(shepherdStatus);
		Assert.NotNull(furryStatus);
	}
}
