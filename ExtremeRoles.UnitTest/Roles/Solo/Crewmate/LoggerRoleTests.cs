using System;
using System.Collections.Generic;
using System.Reflection;
using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class LoggerRoleTests
{
	public LoggerRoleTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupPaletteHelpers();
		MockSetupHelper.SetupObjectImplicitHelpers();
		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);
		MockSetupHelper.SetupLobbyMock();
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();

		var mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)1);

		var mockData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockData.SetupGet(d => d.PlayerId).Returns((byte)1);
		mockData.SetupGet(d => d.IsDead).Returns(false);
		mockData.SetupGet(d => d.Disconnected).Returns(false);
		mockData.SetupGet(d => d.Object).Returns(mockLocalPlayer.Object);
		mockLocalPlayer.SetupGet(p => p.Data).Returns(mockData.Object);

		MockSetupHelper.SetupGameDataMock();
		MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();
		MockSetupHelper.SetupOptionManager();
		SetupGameOptionsManagerMock();

		var shipStateField = typeof(ExtremeRolesPlugin).GetField("<ShipState>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
		shipStateField?.SetValue(null, new ExtremeShipStatus());

		ExtremeRoleManager.GameRole.Clear();

		var clientMock = MockSetupHelper.SetupAmongUsClientMock();
		var mockWriter = new Mock<MessageWriter>(IntPtr.Zero);
		clientMock.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(mockWriter.Object);

		var mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
		mockTranslation.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns((string id, string defaultStr, Il2CppSystem.Object[] parts) => defaultStr ?? id);
	}

	private static void SetupGameOptionsManagerMock()
	{
		if (MockGameOptionsManagerget_InstanceHelper.Instance == null)
		{
			var mockGameOptions = new Mock<IGameOptions>(IntPtr.Zero);
			var mockGameOptionsManager = new Mock<GameOptionsManager>(IntPtr.Zero);
			mockGameOptionsManager.SetupGet(g => g.CurrentGameOptions).Returns(mockGameOptions.Object);

			var mockOptionsMgrHelper = new Mock<MockGameOptionsManagerget_InstanceHelper>();
			mockOptionsMgrHelper.Setup(h => h.Invoke()).Returns(mockGameOptionsManager.Object);
			MockGameOptionsManagerget_InstanceHelper.Instance = mockOptionsMgrHelper.Object;
		}
	}

	[Fact]
	public void RoleSpecificInit_LoadsOptionValuesCorrectly()
	{
		// Arrange
		var logger = new LoggerRole();
		logger.CreateRoleAllOption();

		// Act
		logger.Initialize();

		// Assert
		var rangeField = typeof(LoggerRole).GetField("range", BindingFlags.NonPublic | BindingFlags.Instance);
		var isVisibleAllField = typeof(LoggerRole).GetField("isVisibleAll", BindingFlags.NonPublic | BindingFlags.Instance);

		float range = (float)rangeField?.GetValue(logger)!;
		bool isVisibleAll = (bool)isVisibleAllField?.GetValue(logger)!;

		Assert.Equal(2.5f, range);
		Assert.True(isVisibleAll);
	}

	[Fact]
	public void DetectorData_InitializationAndLogAddition_UpdatesLogList()
	{
		// Arrange
		var data = new LoggerRole.DetectorData(1);

		// Act
		data.Logs.Add("Player 1 passed near detector");

		// Assert
		int logCount = data.Logs.Count;
		string logMessage = data.Logs[0];

		Assert.Equal(1, data.IndexNumber);
		Assert.Equal(1, logCount);
		Assert.Equal("Player 1 passed near detector", logMessage);
	}

	[Fact]
	public void ResetOnMeetingStart_AggregatesActiveAndArchivedLogs_AndClearsDetectorState()
	{
		// Arrange
		MeetingReporter.Reset();
		var reporter = MeetingReporter.Instance;

		var logger = new LoggerRole();
		logger.CreateRoleAllOption();
		logger.Initialize();

		var archivedListField = typeof(LoggerRole).GetField("archivedDetectorLogs", BindingFlags.NonPublic | BindingFlags.Instance);
		var archivedList = (List<LoggerRole.DetectorData>)archivedListField?.GetValue(logger)!;

		var archivedData = new LoggerRole.DetectorData(1);
		archivedData.Logs.Add("Archived Log Entry");
		archivedList.Add(archivedData);

		var activeListField = typeof(LoggerRole).GetField("activeDetectors", BindingFlags.NonPublic | BindingFlags.Instance);
		var activeList = (List<LoggerRole.DetectorBehavior>)activeListField?.GetValue(logger)!;

		var consoleObj = new GameObject();
		var detector = new LoggerRole.DetectorBehavior(logger, 2, consoleObj);
		detector.Logs.Add("Active Log Entry");
		activeList.Add(detector);

		// Act
		logger.ResetOnMeetingStart();

		// Assert
		int archivedCountAfter = archivedList.Count;
		int activeLogsCountAfter = detector.Logs.Count;

		Assert.Equal(0, archivedCountAfter);
		Assert.Equal(0, activeLogsCountAfter);
		Assert.True(reporter.HasChatReport);
	}

	[Fact]
	public void DetectorBehavior_Use_ArchivesLogsAndRestoresAbilityCharge()
	{
		// Arrange
		var logger = new LoggerRole();
		logger.CreateRoleAllOption();
		logger.Initialize();

		var consoleObj = new GameObject();
		var detector = new LoggerRole.DetectorBehavior(logger, 1, consoleObj);
		detector.Logs.Add("Test Event");

		var activeList = (List<LoggerRole.DetectorBehavior>)typeof(LoggerRole).GetField("activeDetectors", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(logger)!;
		activeList.Add(detector);

		// Act
		detector.Use();

		// Assert
		Assert.DoesNotContain(detector, activeList);

		var archivedList = (List<LoggerRole.DetectorData>)typeof(LoggerRole).GetField("archivedDetectorLogs", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(logger)!;
		Assert.Single(archivedList);
		Assert.Equal(1, archivedList[0].IndexNumber);
		Assert.Single(archivedList[0].Logs);
		Assert.Equal("Test Event", archivedList[0].Logs[0]);
	}

	[Fact]
	public void CreateAbility_UseAbility_CleanUp_RpcOps_Update_AndResets_CoverRemainingBranches()
	{
		using var context = new RoleTestContext();
		context.AddCachedRoleSpriteBundle(ExtremeRoleId.Logger);
		context.SetProgressState(ExtremeRoles.Module.SystemType.GameProgressSystem.Progress.Task);
		var prevHasTask = MockPlayerTaskPlayerHasTaskOfTypeHelper.Instance;
		Mock<MockPlayerTaskPlayerHasTaskOfTypeHelper> hasTaskHelper = new();
		hasTaskHelper.Setup(h => h.Invoke<IHudOverrideTask>(It.IsAny<PlayerControl>())).Returns(false);
		MockPlayerTaskPlayerHasTaskOfTypeHelper.Instance = hasTaskHelper.Object;
		var prevMinigame = MockMinigameget_InstanceHelper.Instance;
		Mock<MockMinigameget_InstanceHelper> mgHelper = new();
		mgHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
		MockMinigameget_InstanceHelper.Instance = mgHelper.Object;
		try
		{
			var logger = new LoggerRole();
			logger.CreateRoleAllOption();
			logger.Initialize();
			ExtremeRoleManager.GameRole[1] = logger;

			// Clear consoleSystem so CleanUp sends RPC without spawning new GameObject inside CreateConsoleObj
			typeof(LoggerRole).GetField("consoleSystem", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(logger, null);

			logger.CreateAbility();
			bool canUse = logger.IsAbilityUse();
			bool used = logger.UseAbility();
			bool activating = logger.IsActivating();
			context.ResetRpcBuffers();
			logger.CleanUp();

			// Act - RpcOps SetDetector (self ignored), RemoveDetector, missing role
			Mock<MessageReader> selfSet = new();
			selfSet.SetupSequence(r => r.ReadByte()).Returns((byte)LoggerRole.RpcType.SetDetector).Returns((byte)1);
			selfSet.Setup(r => r.ReadInt32()).Returns(1);
			selfSet.SetupSequence(r => r.ReadSingle()).Returns(1f).Returns(2f);
			LoggerRole.RpcOps(selfSet.Object);

			Mock<MessageReader> rem = new();
			rem.SetupSequence(r => r.ReadByte()).Returns((byte)LoggerRole.RpcType.RemoveDetector).Returns((byte)1);
			rem.Setup(r => r.ReadInt32()).Returns(1);
			LoggerRole.RpcOps(rem.Object);

			Mock<MessageReader> missing = new();
			missing.SetupSequence(r => r.ReadByte()).Returns((byte)LoggerRole.RpcType.RemoveDetector).Returns((byte)99);
			LoggerRole.RpcOps(missing.Object);

			// Act - OnRpcRemoveDetector with existing dummy entry
			var remoteMap = (Dictionary<int, GameObject>)typeof(LoggerRole).GetField("remoteDetectorMap", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(logger)!;
			remoteMap[5] = new Mock<GameObject>(IntPtr.Zero).Object;
			logger.OnRpcRemoveDetector(5);

			// Act - DetectorBehavior properties & Update with nearby player & meeting report with 0 logs
			Mock<Transform> detTf = new(IntPtr.Zero);
			detTf.SetupGet(t => t.position).Returns(Vector3.zero);
			Mock<GameObject> detGo = new(IntPtr.Zero);
			detGo.SetupGet(g => g.transform).Returns(detTf.Object);
			var det = new LoggerRole.DetectorBehavior(logger, 3, detGo.Object);
			var activeList = (List<LoggerRole.DetectorBehavior>)typeof(LoggerRole).GetField("activeDetectors", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(logger)!;
			activeList.Add(det);

			Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
			outfit.SetupGet(o => o.PlayerName).Returns("Passer");
			context.LocalPlayerInfoMock.SetupGet(d => d.DefaultOutfit).Returns(outfit.Object);
			context.SetAllPlayerControls(context.LocalPlayerMock.Object);
			Mock<Il2CppSystem.Collections.Generic.Dictionary<SystemTypes, ISystemType>> sysDict = new(IntPtr.Zero);
			ISystemType dummySys = null!;
			sysDict.Setup(d => d.TryGetValue(It.IsAny<SystemTypes>(), out dummySys)).Returns(false);
			Mock<ShipStatus> ship = new(IntPtr.Zero);
			ship.SetupGet(s => s.Systems).Returns(sysDict.Object);
			context.SetShipStatus(ship.Object);
			logger.Update(context.LocalPlayerMock.Object);

			// Act - comms sabotage active adds NoData log
			hasTaskHelper.Setup(h => h.Invoke<IHudOverrideTask>(It.IsAny<PlayerControl>())).Returns(true);
			logger.Update(context.LocalPlayerMock.Object);

			// Act - sabotage log helper adds Sabotage log
			typeof(LoggerRole).GetMethod("addSabotageLogAll", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(logger, null);
			context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(20f, 20f));
			logger.Update(context.LocalPlayerMock.Object);

			// Act - ResetOnMeetingStart with non-empty logs formats all logs
			int logCountWithSabo = det.Logs.Count;
			MeetingReporter.Reset();
			logger.ResetOnMeetingStart();

			bool canUseDet = det.CanUse(context.LocalPlayerInfoMock.Object);
			float coolTime = det.CoolTime;
			bool checkWall = det.IsCheckWall;
			// Empty detector log branch in ResetOnMeetingStart
			det.Logs.Clear();
			MeetingReporter.Reset();
			logger.ResetOnMeetingStart();
			logger.ResetOnMeetingEnd(null);
			// Collect detector with Button set (restores charge)
			int beforeCollect = ((ExtremeRoles.Module.Ability.Behavior.Interface.ICountBehavior)logger.Button!.Behavior).AbilityCount;
			logger.OnDetectorCollected(det, new LoggerRole.DetectorData(3, det.Logs));
			int afterCollect = ((ExtremeRoles.Module.Ability.Behavior.Interface.ICountBehavior)logger.Button.Behavior).AbilityCount;
			logger.OnDetectorCollected(det, new LoggerRole.DetectorData(3));

			// Assert
			Assert.NotNull(logger.Button);
			Assert.True(canUse);
			Assert.True(used);
			Assert.True(activating);
			Assert.True(context.StartRpcCallCount >= 1);
			Assert.True(canUseDet);
			Assert.Equal(0.0f, coolTime);
			Assert.True(checkWall);
			Assert.Equal(beforeCollect + 1, afterCollect);
			Assert.True(logCountWithSabo >= 2);
			Assert.Empty(remoteMap);
		}
		finally
		{
			MockMinigameget_InstanceHelper.Instance = prevMinigame!;
			MockPlayerTaskPlayerHasTaskOfTypeHelper.Instance = prevHasTask!;
		}
	}
}
