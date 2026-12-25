using System;
using System.Reflection;

using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HatterTests : IDisposable
{
	private static readonly FieldInfo shipStateField = typeof(ExtremeRolesPlugin)
		.GetField("<ShipState>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly object? previousShipState;

	public HatterTests()
	{
		this.previousShipState = shipStateField.GetValue(null);
		shipStateField.SetValue(null, new ExtremeShipStatus());
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		shipStateField.SetValue(null, this.previousShipState);
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Hatter);
		Hatter role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Hatter.HatterOption, bool>(Hatter.HatterOption.CanRepairSabotage));
		Assert.Equal(3, role.Loader.GetValue<Hatter.HatterOption, int>(Hatter.HatterOption.WinCount));
		Assert.True(role.Loader.GetValue<Hatter.HatterOption, bool>(Hatter.HatterOption.HideMeetingTimer));
		HatterStatusModel status = Assert.IsType<HatterStatusModel>(role.Status);
		Assert.False(status.CanReport);
	}

	[Fact]
	public void RoleSpecificInit_RegistersModdedMeetingTimeSystem()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ModdedMeetingTimeSystem>(
			ExtremeSystemType.ModdedMeetingTimeSystem, out _);
		Assert.True(exists);
	}

	[Fact]
	public void ResetOnMeetingEnd_AfterConfiguredSkips_TriggersWinRpc()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingEnd(null);
		role.ResetOnMeetingEnd(null);
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenPlayerExiled_ResetsSkipCount()
	{
		// Arrange
		Hatter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingEnd(null);
		role.ResetOnMeetingEnd(null);
		role.ResetOnMeetingEnd(this.context.LocalPlayerInfoMock.Object);
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}
}
