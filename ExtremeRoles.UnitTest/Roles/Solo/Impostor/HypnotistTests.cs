using System;

using Xunit;

using ExtremeRoles.Compat.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HypnotistTests : IDisposable
{
	private readonly RoleTestContext context;

	public HypnotistTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Hypnotist);
		Hypnotist role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Hypnotist.HypnotistOption, bool>(Hypnotist.HypnotistOption.IsResetKillCoolWhenDollKill));
		Assert.Equal(0, role.Loader.GetValue<Hypnotist.HypnotistOption, int>(Hypnotist.HypnotistOption.DefaultRedAbilityPart));
	}

	[Fact]
	public void Doll_FeatMapModuleAccess_EnablesExpectedConsolePermissions()
	{
		// Arrange
		Hypnotist parent = new();
		parent.CreateRoleAllOption();
		parent.Initialize();
		Doll doll = new(2, 1, parent);

		// Act
		doll.FeatMapModuleAccess(SystemConsoleType.AdminModule);
		doll.FeatMapModuleAccess(SystemConsoleType.SecurityCamera);
		doll.FeatMapModuleAccess(SystemConsoleType.VitalsLabel);

		// Assert
		Assert.True(doll.CanUseAdmin);
		Assert.True(doll.CanUseSecurity);
		Assert.True(doll.CanUseVital);
		Assert.Equal((byte)1, doll.Parent);
		DollStatus status = Assert.IsType<DollStatus>(doll.Status);
		Assert.True(status.IsFakeImpostor);
	}
}
