using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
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
		this.context.EnsureShipState();
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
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
	public void IntroEndSetUp_AndUpdate_ReplacesCompletedTaskThenWins()
	{
		// Arrange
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

		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(1, 1, 1, false, false);
		this.context.SetupGameData(player.Data);
		this.context.ResetRpcBuffers();

		// Act - populate addTask, first update replaces task, second update wins
		role.IntroBeginSetUp();
		role.IntroEndSetUp();
		role.Update(player);
		bool winAfterReplace = role.IsWin;
		int rpcAfterReplace = this.context.StartRpcCallCount;
		role.Update(player);

		// Assert
		Assert.False(winAfterReplace);
		Assert.True(rpcAfterReplace >= 1);
		Assert.True(role.IsWin);
	}

	[Fact]
	public void Update_WhenNotTaskPhaseOrDeadOrTasksIncomplete_DoesNotWin()
	{
		// Arrange
		TaskMaster role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		PlayerControl aliveIncomplete = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);
		PlayerControl deadComplete = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, true, false);

		// Act
		this.context.SetupGameData(aliveIncomplete.Data);
		role.Update(aliveIncomplete);
		this.context.SetupGameData(deadComplete.Data);
		role.Update(deadComplete);
		this.context.SetProgressState(GameProgressSystem.Progress.None);
		PlayerControl aliveComplete = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, false, false);
		this.context.SetupGameData(aliveComplete.Data);
		role.Update(aliveComplete);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void ExiledAction_AndRolePlayerKilledAction_ClearTasksWhenNotWon()
	{
		// Arrange
		TaskMaster role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.HasTask = true;
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", UnityEngine.Vector3.zero, false, false);

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);
		bool hasTaskAfterExile = role.HasTask;
		role.HasTask = true;
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.False(hasTaskAfterExile);
		Assert.False(role.HasTask);
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Exactly(2));
	}

	[Fact]
	public void IsSameTeam_UsesNeutralSameTeam()
	{
		// Arrange
		TaskMaster self = new();
		self.CreateRoleAllOption();
		self.Initialize();
		self.SetControlId(1);
		TaskMaster other = new();
		other.CreateRoleAllOption();
		other.Initialize();
		other.SetControlId(2);

		// Act & Assert
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
	}
}
