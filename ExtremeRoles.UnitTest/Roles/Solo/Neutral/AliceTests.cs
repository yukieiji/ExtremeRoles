using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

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
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.AliceShipBroken);
			this.context.EnsureShipState();
		}
		catch
		{
			this.context.Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void Initialize_ConfiguresAliceOptions()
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
	public void RolePlayerKilledAction_ByCrewmate_DoesNotWin()
	{
		// Arrange
		Alice role = createInitializedAlice(50, 0);
		var (crewKiller, _) = RoleTestContext.CreatePlayerMock(3, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		setupSingleTask(this.context.LocalPlayerInfoMock, true);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, crewKiller.Object);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void RolePlayerKilledAction_ByImpostorBeforeKillThreshold_DoesNotWin()
	{
		// Arrange
		Alice role = createInitializedAlice(50, 1);
		var (impKiller, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		setupSingleTask(this.context.LocalPlayerInfoMock, true);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, impKiller.Object);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void RolePlayerKilledAction_ByImpostorWhenThresholdsMet_WinsAndSendsWinRpc()
	{
		// Arrange
		Alice role = createInitializedAlice(50, 1);
		var (impKiller, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		setupSingleTask(this.context.LocalPlayerInfoMock, true);
		role.OnStartKill();
		role.OnEndKill();
		this.context.ResetRpcBuffers();

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, impKiller.Object);

		// Assert
		Assert.True(role.IsWin);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void UseAbility_SendsShipBrokenRpcAndReplacesCompletedTask()
	{
		// Arrange
		Alice role = createInitializedAlice(0, 0);
		ExtremeRoleManager.GameRole[1] = role;
		var (crewPlayer, crewInfo) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		setupSingleTask(crewInfo, true);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(crewPlayer.Object);
		setupShipWithTasks();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)1, this.context.WrittenBytes[0]);
		Assert.Equal((byte)2, this.context.WrittenBytes[1]);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.AliceShipBroken,
				It.IsAny<Hazel.SendOption>(),
				It.IsAny<int>()),
			Times.Once);
		crewInfo.Verify(i => i.MarkDirty(), Times.Once);
	}

	[Fact]
	public void ShipBroken_WhenCallerNotAlice_DoesNotMarkDirty()
	{
		// Arrange
		var (_, crewInfo) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		setupSingleTask(crewInfo, true);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();

		// Act
		Alice.ShipBroken(99, 2, [1]);

		// Assert
		crewInfo.Verify(i => i.MarkDirty(), Times.Never);
	}

	[Fact]
	public void ShipBroken_WhenTargetNotFound_DoesNotMarkDirty()
	{
		// Arrange
		Alice role = createInitializedAlice(0, 0);
		ExtremeRoleManager.GameRole[1] = role;
		var (_, crewInfo) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		setupSingleTask(crewInfo, true);

		// Act
		Alice.ShipBroken(1, 99, [1]);

		// Assert
		crewInfo.Verify(i => i.MarkDirty(), Times.Never);
	}

	[Fact]
	public void IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		Alice self = createInitializedAlice(0, 0);
		self.SetControlId(1);

		// Act
		bool same = self.IsSameTeam(self);

		// Assert
		Assert.True(same);
	}

	[Fact]
	public void IsSameTeam_WhenDifferentControlId_ReturnsFalse()
	{
		// Arrange
		Alice self = createInitializedAlice(0, 0);
		self.SetControlId(1);
		Alice other = createInitializedAlice(0, 0);
		other.SetControlId(99);

		// Act
		bool diff = self.IsSameTeam(other);

		// Assert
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

	private void setupShipWithTasks()
	{
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		Mock<NormalPlayerTask> longTask = new(IntPtr.Zero);
		longTask.SetupGet(t => t.Index).Returns(1);
		Mock<NormalPlayerTask> commonTask = new(IntPtr.Zero);
		commonTask.SetupGet(t => t.Index).Returns(2);
		Mock<NormalPlayerTask> shortTask = new(IntPtr.Zero);
		shortTask.SetupGet(t => t.Index).Returns(3);
		ship.SetupGet(s => s.LongTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([longTask.Object]));
		ship.SetupGet(s => s.CommonTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([commonTask.Object]));
		ship.SetupGet(s => s.ShortTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([shortTask.Object]));
		this.context.SetShipStatus(ship.Object);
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
