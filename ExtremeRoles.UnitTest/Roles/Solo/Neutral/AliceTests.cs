using System;
using System.Collections.Generic;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AliceTests : IDisposable
{
	private readonly RoleTestContext context;

	public AliceTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.AliceShipBroken);
		this.context.EnsureShipState();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_ConfigureAliceProperties()
	{
		// Arrange
		Alice role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Alice.AliceOption.CanUseSabotage, 1);
		this.context.SetOptionSelection(role.Loader, Alice.AliceOption.WinTaskRate, 5);
		this.context.SetOptionSelection(role.Loader, Alice.AliceOption.WinKillNum, 2);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.UseSabotage);
		Assert.True(role.HasTask);
		Assert.Equal(ExtremeRoleId.Alice, role.Core.Id);
	}

	[Fact]
	public void CreateAbility_CreatesCountButton()
	{
		// Arrange
		Alice role = createInitializedAlice(0, 0);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void RolePlayerKilledAction_ByImpostor_WinsOnlyWhenKillAndTaskThresholdsMet()
	{
		// Arrange
		Alice role = createInitializedAlice(50, 1);
		var (impKiller, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (crewKiller, _) = RoleTestContext.CreatePlayerMock(3, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		setupSingleTask(this.context.LocalPlayerInfoMock, true);

		// Act (crew killer ignored)
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, crewKiller.Object);
		bool winByCrew = role.IsWin;

		// Act (impostor killer before kill count met)
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, impKiller.Object);
		bool winBeforeKillCount = role.IsWin;

		// Act (after kill count met)
		role.OnStartKill();
		role.OnEndKill();
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, impKiller.Object);
		bool winAfterKillCount = role.IsWin;

		// Assert
		Assert.False(winByCrew);
		Assert.False(winBeforeKillCount);
		Assert.True(winAfterKillCount);
	}

	[Fact]
	public void UseAbility_AndShipBroken_SendRpcAndReplaceCompletedTask()
	{
		// Arrange
		Alice role = createInitializedAlice(0, 0);
		ExtremeRoleManager.GameRole[1] = role;
		var (crewPlayer, crewInfo) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		setupSingleTask(crewInfo, true);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(crewPlayer.Object);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		Mock<NormalPlayerTask> longTask = new(IntPtr.Zero);
		longTask.SetupGet(t => t.Index).Returns(1);
		Mock<NormalPlayerTask> commonTask = new(IntPtr.Zero);
		commonTask.SetupGet(t => t.Index).Returns(2);
		Mock<NormalPlayerTask> shortTask = new(IntPtr.Zero);
		shortTask.SetupGet(t => t.Index).Returns(3);
		ship.SetupGet(s => s.LongTasks).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>([longTask.Object]));
		ship.SetupGet(s => s.CommonTasks).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>([commonTask.Object]));
		ship.SetupGet(s => s.ShortTasks).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>([shortTask.Object]));
		this.context.SetShipStatus(ship.Object);
		this.context.ResetRpcBuffers();

		// Act
		Alice.ShipBroken(99, 2, [1]);
		Alice.ShipBroken(1, 99, [1]);
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
		crewInfo.Verify(i => i.MarkDirty(), Times.Once);
	}

	[Fact]
	public void IsSameTeam_AndMeetingHooks_UseNeutralSameTeam()
	{
		// Arrange
		Alice self = createInitializedAlice(0, 0);
		Alice other = createInitializedAlice(0, 0);
		other.SetControlId(99);
		self.SetControlId(1);

		// Act
		bool same = self.IsSameTeam(self);
		bool diff = self.IsSameTeam(other);
		self.ResetOnMeetingStart();
		self.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(same);
		Assert.False(diff);
	}

	private Alice createInitializedAlice(int winTaskRatePercent, int winKillNum)
	{
		Alice role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Alice.AliceOption.WinTaskRate, winTaskRatePercent / 10);
		this.context.SetOptionSelection(role.Loader, Alice.AliceOption.WinKillNum, winKillNum);
		role.Initialize();
		return role;
	}

	private static void setupSingleTask(Mock<NetworkedPlayerInfo> infoMock, bool completed)
	{
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(completed);
		task.SetupGet(t => t.Id).Returns((uint)10);
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> list =
			RoleTestContext.CreateIl2CppListMock(task.Object);
		list.SetupSet(l => l[0] = It.IsAny<NetworkedPlayerInfo.TaskInfo>());
		infoMock.SetupGet(i => i.Tasks).Returns(list.Object);
	}
}
