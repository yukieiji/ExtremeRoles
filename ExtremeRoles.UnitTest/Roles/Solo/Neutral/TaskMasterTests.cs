using System;
using System.Reflection;

using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TaskMasterTests : IDisposable
{
	private static readonly FieldInfo shipStateField = typeof(ExtremeRolesPlugin)
		.GetField("<ShipState>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly object? previousShipState;

	public TaskMasterTests()
	{
		this.previousShipState = shipStateField.GetValue(null);
		shipStateField.SetValue(null, new ExtremeShipStatus());
		this.context = new RoleTestContext();
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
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
	public void Update_WhenAllTasksCompleteAndNoAdditionalTasks_SetsIsWinTrue()
	{
		// Arrange
		TaskMaster role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, false, false);
		this.context.SetupGameData(player.Data);

		// Act
		role.Update(player);

		// Assert
		Assert.True(role.IsWin);
	}

	[Fact]
	public void Update_WhenTasksIncomplete_DoesNotWin()
	{
		// Arrange
		TaskMaster role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);
		this.context.SetupGameData(player.Data);

		// Act
		role.Update(player);

		// Assert
		Assert.False(role.IsWin);
	}

	[Fact]
	public void ExiledAction_WhenNotWon_DisablesHasTaskAndClearsTasks()
	{
		// Arrange
		TaskMaster role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.HasTask = true;
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.HasTask);
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Once);
	}
}
