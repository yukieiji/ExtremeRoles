using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AliceTests : IDisposable
{
	private static readonly FieldInfo shipStateField = typeof(ExtremeRolesPlugin)
		.GetField("<ShipState>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly object? previousShipState;

	public AliceTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Alice);
		Alice role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Alice.AliceOption, bool>(Alice.AliceOption.CanUseSabotage));
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(1, role.Loader.GetValue<Alice.AliceOption, int>(Alice.AliceOption.RevartLongTaskNum));
		Assert.Equal(1, role.Loader.GetValue<Alice.AliceOption, int>(Alice.AliceOption.RevartCommonTaskNum));
		Assert.Equal(1, role.Loader.GetValue<Alice.AliceOption, int>(Alice.AliceOption.RevartNormalTaskNum));
	}

	[Fact]
	public void RolePlayerKilledAction_WhenKilledByImpostorAndConditionsMet_SetsIsWinTrue()
	{
		// Arrange
		Alice role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		Mock<NetworkedPlayerInfo.TaskInfo> taskMock = new(IntPtr.Zero);
		taskMock.SetupGet(t => t.Complete).Returns(true);
		this.context.LocalPlayerInfoMock.SetupGet(d => d.Tasks)
			.Returns(RoleTestContext.CreateIl2CppListMock(taskMock.Object).Object);
		var (killerMock, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		this.context.ResetRpcBuffers();

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killerMock.Object);

		// Assert
		Assert.True(role.IsWin);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenKilledByCrewmate_DoesNotWin()
	{
		// Arrange
		Alice role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (killerMock, _) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killerMock.Object);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void OnEndKill_IncrementsKillCount()
	{
		// Arrange
		Alice role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		FieldInfo killCountField = typeof(Alice).GetField("killCount", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		role.OnEndKill();

		// Assert
		Assert.Equal(1, (int)killCountField.GetValue(role)!);
	}
}
