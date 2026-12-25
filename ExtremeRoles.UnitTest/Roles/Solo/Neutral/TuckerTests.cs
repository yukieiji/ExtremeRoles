using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Neutral.Tucker;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TuckerTests : IDisposable
{
	private readonly RoleTestContext context;

	public TuckerTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Tucker);
		TuckerRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Tucker, role.Core.Id);
	}

	[Fact]
	public void ButtonSetter_WhenNotMultiModal_ThrowsArgumentException()
	{
		// Arrange
		TuckerRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, KillerCommonOption.HasOtherKillCool, 1);
		role.Initialize();

		// Act
		Exception? ex = Record.Exception(() => role.Button = null);

		// Assert
		Assert.IsType<ArgumentException>(ex);
	}

	[Fact]
	public void RoleSpecificInit_RegistersTuckerShadowSystem()
	{
		// Arrange
		TuckerRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, KillerCommonOption.HasOtherKillCool, 1);

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<TuckerShadowSystem>(TuckerShadowSystem.Type, out _);
		Assert.True(exists);
	}
}
