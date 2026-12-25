using System;

using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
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
	public void RoleSpecificInit_Update_Exiled_AndKilled_RunHandlerLifecycle()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		Snatcher role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> emptyTasks =
			RoleTestContext.CreateIl2CppListMock<NetworkedPlayerInfo.TaskInfo>();
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(emptyTasks.Object);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		string tag = role.GetRoleTag();
		role.Update(this.context.LocalPlayerMock.Object);
		role.ExiledAction(this.context.LocalPlayerMock.Object);
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.Equal("Sn", tag);
	}

	[Fact]
	public void SnatcherAbilityHandler_WhenWaitTimerPositive_DecrementsTimerWithoutReplacing()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		var prevDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(0.05f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		try
		{
			Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
			Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskList =
				RoleTestContext.CreateIl2CppListMock(task.Object);
			this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(taskList.Object);
			SnatcherAbilityHandler handler = new(option);

			// Act
			handler.Update(this.context.LocalPlayerMock.Object);

			// Assert
			float timer = (float)typeof(SnatcherAbilityHandler)
				.GetField("waitTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.GetValue(handler)!;
			Assert.True(timer < 0.1f);
		}
		finally
		{
			MockTimeget_deltaTimeHelper.Instance = prevDelta!;
		}
	}

	[Fact]
	public void SnatcherAbilityHandler_WhenTimerElapsed_SkipsEmergencyAndImportantTasks()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		var prevDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(1.0f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		var prevTaskIsEmerg = MockPlayerTaskTaskIsEmergencyHelper.Instance;
		Mock<MockPlayerTaskTaskIsEmergencyHelper> emerg = new();
		emerg.Setup(h => h.Invoke(It.IsAny<PlayerTask>())).Returns(true);
		MockPlayerTaskTaskIsEmergencyHelper.Instance = emerg.Object;
		try
		{
			Mock<NormalPlayerTask> unlockTask = new(IntPtr.Zero);
			Mock<GameObject> normalGo = new(IntPtr.Zero);
			Mock<PlayerTask> normalTask = new(IntPtr.Zero);
			normalTask.SetupGet(t => t.gameObject).Returns(normalGo.Object);

			Mock<NetworkedPlayerInfo.TaskInfo> taskInfo = new(IntPtr.Zero);
			Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskInfos =
				RoleTestContext.CreateIl2CppListMock(taskInfo.Object);
			this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(taskInfos.Object);

			Mock<Il2CppSystem.Collections.Generic.List<PlayerTask>> myTasks = new(IntPtr.Zero);
			myTasks.SetupGet(l => l.Count).Returns(1);
			myTasks.SetupGet(l => l[0]).Returns(normalTask.Object);
			this.context.LocalPlayerMock.SetupGet(p => p.myTasks).Returns(myTasks.Object);

			SnatcherAbilityHandler handler = new(option);
			typeof(SnatcherAbilityHandler)
				.GetField("task", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.SetValue(handler, unlockTask.Object);
			typeof(SnatcherAbilityHandler)
				.GetField("waitTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.SetValue(handler, -0.1f);

			// Act
			handler.Update(this.context.LocalPlayerMock.Object);

			// Assert
			float resetTimer = (float)typeof(SnatcherAbilityHandler)
				.GetField("waitTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.GetValue(handler)!;
			Assert.Equal(1.0f, resetTimer, 3);
			normalTask.Verify(t => t.OnRemove(), Times.Never);
		}
		finally
		{
			MockTimeget_deltaTimeHelper.Instance = prevDelta!;
			MockPlayerTaskTaskIsEmergencyHelper.Instance = prevTaskIsEmerg!;
		}
	}

	[Fact]
	public void SnatcherAbilityHandler_GetTask_ThrowsWhenUnlockSafeNotFound()
	{
		// Arrange
		Mock<ShipStatus> airship = new(IntPtr.Zero);
		airship.SetupGet(s => s.LongTasks).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>(0));
		airship.SetupGet(s => s.CommonTasks).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>(0));
		airship.SetupGet(s => s.ShortTasks).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>(0));
		var getTaskMethod = typeof(SnatcherAbilityHandler)
			.GetMethod("getTask", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
		this.context.SetShipStatus(airship.Object);
		var prevOpts = MockGameOptionsManagerget_InstanceHelper.Instance;
		Mock<AmongUs.GameOptions.IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(AmongUs.GameOptions.ByteOptionNames.MapId)).Returns((byte)4);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optsHelper = new();
		optsHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optsHelper.Object;
		try
		{
			// Act
			Exception? ex = Record.Exception(() => getTaskMethod.Invoke(null, [this.context.LocalPlayerMock.Object]));

			// Assert
			Assert.NotNull(ex);
			Assert.IsType<InvalidOperationException>(ex.InnerException);
		}
		finally
		{
			MockGameOptionsManagerget_InstanceHelper.Instance = prevOpts!;
		}
	}
}
