using System;

using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SnatcherTests : IDisposable
{
	private readonly RoleTestContext context;

	public SnatcherTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GetRoleTag_ReturnsSn()
	{
		// Arrange
		Snatcher role = new();

		// Act
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Sn", tag);
	}

	[Fact]
	public void RoleSpecificInit_AppliesDefaultLiberalSettings()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.UseVent, 0);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LiberalVison, 6);
		float expectedVision = option.GetValue<LiberalGlobalSetting, float>(LiberalGlobalSetting.LiberalVison);
		Snatcher role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.False(role.IsApplyEnvironmentVision);
		Assert.False(role.UseVent);
		Assert.Equal(expectedVision, role.Vision, 3);
	}

	[Fact]
	public void Update_WhenTaskCompleted_SendsTaskMoneyRpc()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.TaskCompletedMoney, 6);
		LiberalMoneyBankSystem bank = ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		Mock<NetworkedPlayerInfo.TaskInfo> doneTask = new(IntPtr.Zero);
		doneTask.SetupGet(t => t.Id).Returns((uint)1);
		doneTask.SetupGet(t => t.Complete).Returns(true);
		Mock<NetworkedPlayerInfo.TaskInfo> pendingTask = new(IntPtr.Zero);
		pendingTask.SetupGet(t => t.Id).Returns((uint)2);
		pendingTask.SetupGet(t => t.Complete).Returns(false);
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(
			RoleTestContext.CreateIl2CppListMock(doneTask.Object, pendingTask.Object).Object);

		Snatcher role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		var previousDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(0.05f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		try
		{
			this.context.ResetRpcBuffers();

			// Act
			role.Update(this.context.LocalPlayerMock.Object);
			role.Update(this.context.LocalPlayerMock.Object);

			// Assert
			Assert.Equal(7.0f, bank.Money, 3);
			Assert.Equal((byte)LiberalMoneyBankSystem.SystemType, this.context.LastSentSystemBytes[0]);
			Assert.Equal((byte)LiberalMoneyBankSystem.Ops.Add, this.context.LastSentSystemBytes[1]);
			Assert.Equal((byte)1, this.context.LastSentSystemBytes[2]);
			Assert.Equal((byte)LiberalMoneyHistory.Reason.AddOnTask, this.context.LastSentSystemBytes[3]);
		}
		finally
		{
			MockTimeget_deltaTimeHelper.Instance = previousDelta!;
		}
	}

	[Fact]
	public void ExiledAction_WhenLocalPlayer_ClearsTasks()
	{
		// Arrange
		Snatcher role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Once);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenLocalPlayer_ClearsTasks()
	{
		// Arrange
		Snatcher role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Once);
	}

	[Fact]
	public void SnatcherAbilityHandler_WhenWaitTimerPositive_DoesNotAttemptTaskReplacement()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		Mock<ShipStatus> airship = createAirshipWithoutUnlockSafe();
		this.context.SetShipStatus(airship.Object);

		var previousDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(0.05f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		var previousOpts = MockGameOptionsManagerget_InstanceHelper.Instance;
		setMapId(4);
		try
		{
			Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
			Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskList =
				RoleTestContext.CreateIl2CppListMock(task.Object);
			this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(taskList.Object);
			SnatcherAbilityHandler handler = new(option);

			// Act
			Exception? ex = Record.Exception(() => handler.Update(this.context.LocalPlayerMock.Object));

			// Assert
			Assert.Null(ex);
			airship.VerifyGet(s => s.LongTasks, Times.Never);
		}
		finally
		{
			MockGameOptionsManagerget_InstanceHelper.Instance = previousOpts!;
			MockTimeget_deltaTimeHelper.Instance = previousDelta!;
		}
	}

	[Fact]
	public void SnatcherAbilityHandler_WhenTimerElapsed_SkipsEmergencyTasks()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		Mock<GameObject> unlockGo = new(IntPtr.Zero);
		unlockGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<NormalPlayerTask> unlockTask = new(IntPtr.Zero);
		unlockTask.SetupGet(t => t.TaskType).Returns(TaskTypes.UnlockSafe);
		unlockTask.SetupGet(t => t.gameObject).Returns(unlockGo.Object);

		Mock<ShipStatus> airship = new(IntPtr.Zero);
		airship.SetupGet(s => s.LongTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>([unlockTask.Object]));
		airship.SetupGet(s => s.CommonTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		airship.SetupGet(s => s.ShortTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		this.context.SetShipStatus(airship.Object);

		var previousDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(0.2f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		var previousTaskIsEmerg = MockPlayerTaskTaskIsEmergencyHelper.Instance;
		Mock<MockPlayerTaskTaskIsEmergencyHelper> emerg = new();
		emerg.Setup(h => h.Invoke(It.IsAny<PlayerTask>())).Returns(true);
		MockPlayerTaskTaskIsEmergencyHelper.Instance = emerg.Object;
		var previousOpts = MockGameOptionsManagerget_InstanceHelper.Instance;
		setMapId(4);
		try
		{
			Mock<GameObject> normalGo = new(IntPtr.Zero);
			Mock<PlayerTask> normalTask = new(IntPtr.Zero);
			normalTask.SetupGet(t => t.gameObject).Returns(normalGo.Object);

			Mock<NetworkedPlayerInfo.TaskInfo> taskInfo = new(IntPtr.Zero);
			this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(
				RoleTestContext.CreateIl2CppListMock(taskInfo.Object).Object);

			Mock<Il2CppSystem.Collections.Generic.List<PlayerTask>> myTasks = new(IntPtr.Zero);
			myTasks.SetupGet(l => l.Count).Returns(1);
			myTasks.SetupGet(l => l[0]).Returns(normalTask.Object);
			this.context.LocalPlayerMock.SetupGet(p => p.myTasks).Returns(myTasks.Object);

			SnatcherAbilityHandler handler = new(option);

			// Act
			handler.Update(this.context.LocalPlayerMock.Object);
			handler.Update(this.context.LocalPlayerMock.Object);

			// Assert
			normalTask.Verify(t => t.OnRemove(), Times.Never);
			airship.VerifyGet(s => s.LongTasks, Times.Once);
		}
		finally
		{
			MockGameOptionsManagerget_InstanceHelper.Instance = previousOpts!;
			MockTimeget_deltaTimeHelper.Instance = previousDelta!;
			MockPlayerTaskTaskIsEmergencyHelper.Instance = previousTaskIsEmerg!;
		}
	}

	[Fact]
	public void SnatcherAbilityHandler_WhenTimerElapsedAndUnlockSafeMissing_ThrowsInvalidOperationException()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		Mock<ShipStatus> airship = createAirshipWithoutUnlockSafe();
		this.context.SetShipStatus(airship.Object);

		var previousDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(0.2f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		var previousOpts = MockGameOptionsManagerget_InstanceHelper.Instance;
		setMapId(4);
		try
		{
			Mock<NetworkedPlayerInfo.TaskInfo> taskInfo = new(IntPtr.Zero);
			this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(
				RoleTestContext.CreateIl2CppListMock(taskInfo.Object).Object);
			SnatcherAbilityHandler handler = new(option);
			handler.Update(this.context.LocalPlayerMock.Object);

			// Act
			Exception? ex = Record.Exception(() => handler.Update(this.context.LocalPlayerMock.Object));

			// Assert
			Assert.IsType<InvalidOperationException>(ex);
		}
		finally
		{
			MockGameOptionsManagerget_InstanceHelper.Instance = previousOpts!;
			MockTimeget_deltaTimeHelper.Instance = previousDelta!;
		}
	}

	private static Mock<ShipStatus> createAirshipWithoutUnlockSafe()
	{
		Mock<ShipStatus> airship = new(IntPtr.Zero);
		airship.SetupGet(s => s.LongTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		airship.SetupGet(s => s.CommonTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		airship.SetupGet(s => s.ShortTasks).Returns(new Il2CppReferenceArray<NormalPlayerTask>(0));
		return airship;
	}

	private static void setMapId(byte mapId)
	{
		Mock<IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns(mapId);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optsHelper = new();
		optsHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optsHelper.Object;
	}
}
