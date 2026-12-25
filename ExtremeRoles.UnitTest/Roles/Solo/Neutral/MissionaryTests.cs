using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral.Missionary;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MissionaryTests : IDisposable
{
	private readonly RoleTestContext context;

	public MissionaryTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.MissionaryPropagate);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Missionary);
		MissionaryRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<MissionaryRole.MissionaryOption, bool>(MissionaryRole.MissionaryOption.TellDeparture));
		Assert.Equal(1.2f, role.Loader.GetValue<MissionaryRole.MissionaryOption, float>(MissionaryRole.MissionaryOption.PropagateRange), 2);
		Assert.False(role.Loader.GetValue<MissionaryRole.MissionaryOption, bool>(MissionaryRole.MissionaryOption.IsUseSolemnJudgment));
	}

	[Fact]
	public void RoleSpecificInit_InitializesStatusAndAbilityHandler()
	{
		// Arrange
		MissionaryRole role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.IsType<MissionaryStatus>(role.Status);
		Assert.IsType<MissionaryAbility>(role.AbilityClass);
	}

	[Fact]
	public void UseAbility_WhenTargetNull_ReturnsFalse()
	{
		// Arrange
		MissionaryRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}
}
