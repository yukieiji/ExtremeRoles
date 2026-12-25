using System;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TaskMasterTests : IDisposable
{
	private readonly RoleTestContext context;

	public TaskMasterTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.TaskMaster);
		TaskMaster role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<TaskMaster.TaskMasterOption, bool>(TaskMaster.TaskMasterOption.CanUseSabotage));
		Assert.Equal(1, role.Loader.GetValue<TaskMaster.TaskMasterOption, int>(TaskMaster.TaskMasterOption.AddCommonTaskNum));
		Assert.Equal(1, role.Loader.GetValue<TaskMaster.TaskMasterOption, int>(TaskMaster.TaskMasterOption.AddLongTaskNum));
		Assert.Equal(1, role.Loader.GetValue<TaskMaster.TaskMasterOption, int>(TaskMaster.TaskMasterOption.AddNormalTaskNum));
	}

	[Fact]
	public void Update_WhenCompletedTaskAndAddTaskAvailable_ReplacesTaskViaRpc()
	{
		// Arrange
		TaskMaster role = createTaskMasterWithOneCommonTask();
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(1, 1, 1, false, false);
		this.context.SetupGameData(player.Data);
		role.IntroEndSetUp();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.Update(player);

		// Assert
		Assert.False(role.IsWin);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ReplaceTask,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1], this.context.WrittenBytes);
	}

	[Fact]
	public void Update_WhenAllTasksCompletedAndNoAddTaskLeft_SetsIsWinAndSendsRpc()
	{
		// Arrange
		TaskMaster role = createTaskMasterWithOneCommonTask();
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(1, 1, 1, false, false);
		this.context.SetupGameData(player.Data);
		role.IntroEndSetUp();
		role.Update(player);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.Update(player);

		// Assert
		Assert.True(role.IsWin);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.SetRoleWin,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1], this.context.WrittenBytes);
	}

	[Fact]
	public void Update_WhenTasksIncomplete_DoesNotWin()
	{
		// Arrange
		TaskMaster role = createInitializedTaskMaster();
		PlayerControl aliveIncomplete = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);
		this.context.SetupGameData(aliveIncomplete.Data);

		// Act
		role.Update(aliveIncomplete);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void Update_WhenPlayerDead_DoesNotWin()
	{
		// Arrange
		TaskMaster role = createInitializedTaskMaster();
		PlayerControl deadComplete = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, true, false);
		this.context.SetupGameData(deadComplete.Data);

		// Act
		role.Update(deadComplete);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void Update_WhenNotTaskPhase_DoesNotWin()
	{
		// Arrange
		TaskMaster role = createInitializedTaskMaster();
		this.context.SetProgressState(GameProgressSystem.Progress.None);
		PlayerControl aliveComplete = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, false, false);
		this.context.SetupGameData(aliveComplete.Data);

		// Act
		role.Update(aliveComplete);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void ExiledAction_WhenNotWon_ClearsTasks()
	{
		// Arrange
		TaskMaster role = createInitializedTaskMaster();
		role.HasTask = true;
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.HasTask);
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Once);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenNotWon_ClearsTasks()
	{
		// Arrange
		TaskMaster role = createInitializedTaskMaster();
		role.HasTask = true;
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.False(role.HasTask);
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Once);
	}

	[Fact]
	public void ExiledAction_WhenAlreadyWon_KeepsTasks()
	{
		// Arrange
		TaskMaster role = createInitializedTaskMaster();
		role.HasTask = true;
		role.IsWin = true;
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.HasTask);
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Never);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenAlreadyWon_KeepsTasks()
	{
		// Arrange
		TaskMaster role = createInitializedTaskMaster();
		role.HasTask = true;
		role.IsWin = true;
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.True(role.HasTask);
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Never);
	}

	[Fact]
	public void IsSameTeam_WithSameControlId_ReturnsTrue()
	{
		// Arrange
		TaskMaster self = createInitializedTaskMaster();
		self.SetControlId(1);

		// Act
		bool sameTeam = self.IsSameTeam(self);

		// Assert
		Assert.True(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithDifferentControlId_ReturnsFalse()
	{
		// Arrange
		TaskMaster self = createInitializedTaskMaster();
		self.SetControlId(1);
		TaskMaster other = createInitializedTaskMaster();
		other.SetControlId(2);

		// Act
		bool sameTeam = self.IsSameTeam(other);

		// Assert
		Assert.False(sameTeam);
	}

	private static TaskMaster createInitializedTaskMaster()
	{
		TaskMaster role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}

	private TaskMaster createTaskMasterWithOneCommonTask()
	{
		TaskMaster role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, TaskMaster.TaskMasterOption.AddCommonTaskNum, 1);
		this.context.SetOptionSelection(role.Loader, TaskMaster.TaskMasterOption.AddLongTaskNum, 0);
		this.context.SetOptionSelection(role.Loader, TaskMaster.TaskMasterOption.AddNormalTaskNum, 0);
		role.Initialize();

		Mock<NormalPlayerTask> commonTask = new(IntPtr.Zero);
		commonTask.SetupGet(t => t.Index).Returns(7);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.CommonTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([commonTask.Object]));
		ship.SetupGet(s => s.LongTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([commonTask.Object]));
		ship.SetupGet(s => s.ShortTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([commonTask.Object]));
		this.context.SetShipStatus(ship.Object);
		return role;
	}
}
