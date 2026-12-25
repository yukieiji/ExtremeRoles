using System;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MonikaTests : IDisposable
{
	private readonly RoleTestContext context;

	public MonikaTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Monika);
		Monika role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.IsSoloTeam));
		Assert.False(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.CanUseVent));
		Assert.False(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.CanUseSabotage));
		Assert.True(role.Loader.GetValue<Monika.Ops, bool>(Monika.Ops.UseOtherButton));
		Assert.Equal(1.3f, role.Loader.GetValue<Monika.Ops, float>(Monika.Ops.Range), 2);
	}

	[Fact]
	public void RoleSpecificInit_RegistersTrashAndMeetingNumSystems()
	{
		// Arrange
		Monika role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Monika.Ops.CanSeeTrash, 1);
		this.context.SetOptionSelection(role.Loader, Monika.Ops.UseOtherButton, 0);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.IsSoloTeam);
		Assert.IsType<MonikaAbilityHandler>(role.AbilityClass);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<MonikaTrashSystem>(ExtremeSystemType.MonikaTrashSystem, out _));
	}

	[Fact]
	public void MonikaAbilityHandler_WhenFromPlayerNull_DoesNotBlockKill()
	{
		// Arrange
		MonikaTrashSystem trashSystem = new(true);
		MonikaAbilityHandler handler = new(trashSystem);

		// Act
		bool blocked = handler.IsBlockKillFrom(null);

		// Assert
		Assert.False(blocked);
	}
}
