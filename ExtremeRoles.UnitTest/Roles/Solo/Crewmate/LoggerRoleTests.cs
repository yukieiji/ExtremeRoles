using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LoggerRoleTests : IDisposable
{
	private static readonly FieldInfo rangeField = typeof(LoggerRole)
		.GetField("range", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo isVisibleAllField = typeof(LoggerRole)
		.GetField("isVisibleAll", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo activeDetectorsField = typeof(LoggerRole)
		.GetField("activeDetectors", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo archivedLogsField = typeof(LoggerRole)
		.GetField("archivedDetectorLogs", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo remoteDetectorMapField = typeof(LoggerRole)
		.GetField("remoteDetectorMap", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo consoleSystemField = typeof(LoggerRole)
		.GetField("consoleSystem", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo playerPosField = typeof(LoggerRole)
		.GetField("playerPos", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo detectorCounterField = typeof(LoggerRole)
		.GetField("detectorCounter", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo chatReportField = typeof(MeetingReporter)
		.GetField("chatReport", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockPlayerTaskPlayerHasTaskOfTypeHelper? prevHasTaskHelper;
	private readonly MockMinigameget_InstanceHelper? prevMinigameHelper;
	private readonly MockObjectDestroyHelper2? prevDestroyHelper;
	private readonly Mock<MockPlayerTaskPlayerHasTaskOfTypeHelper> hasTaskHelperMock;
	private readonly Mock<MockObjectDestroyHelper2> destroyHelperMock;

	public LoggerRoleTests()
	{
		this.prevHasTaskHelper = MockPlayerTaskPlayerHasTaskOfTypeHelper.Instance;
		this.prevMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.prevDestroyHelper = MockObjectDestroyHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Logger);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);

			this.hasTaskHelperMock = new Mock<MockPlayerTaskPlayerHasTaskOfTypeHelper>();
			this.hasTaskHelperMock.Setup(h => h.Invoke<IHudOverrideTask>(It.IsAny<PlayerControl>())).Returns(false);
			MockPlayerTaskPlayerHasTaskOfTypeHelper.Instance = this.hasTaskHelperMock.Object;

			Mock<MockMinigameget_InstanceHelper> mgHelper = new();
			mgHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
			MockMinigameget_InstanceHelper.Instance = mgHelper.Object;

			this.destroyHelperMock = new Mock<MockObjectDestroyHelper2>();
			this.destroyHelperMock.Setup(d => d.Invoke(It.IsAny<UnityEngine.Object>()));
			MockObjectDestroyHelper2.Instance = this.destroyHelperMock.Object;

			MeetingReporter.Reset();
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MeetingReporter.Reset();
		MockObjectDestroyHelper2.Instance = this.prevDestroyHelper!;
		MockMinigameget_InstanceHelper.Instance = this.prevMinigameHelper!;
		MockPlayerTaskPlayerHasTaskOfTypeHelper.Instance = this.prevHasTaskHelper!;
		this.context.Dispose();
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
		Assert.Equal(2.5f, (float)rangeField.GetValue(logger)!);
		Assert.True((bool)isVisibleAllField.GetValue(logger)!);
	}

	[Fact]
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		var logger = createInitializedLogger();

		// Act
		logger.CreateAbility();

		// Assert
		Assert.NotNull(logger.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenCommonUseAndNoMinigame_ReturnsTrue()
	{
		// Arrange
		var logger = createInitializedLogger();

		// Act
		bool canUse = logger.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_StoresLocalPlayerPositionAndReturnsTrue()
	{
		// Arrange
		var logger = createInitializedLogger();
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(3.0f, 4.0f));

		// Act
		bool used = logger.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(new Vector2(3.0f, 4.0f), (Vector2)playerPosField.GetValue(logger)!);
	}

	[Fact]
	public void IsActivating_WhenLocalPlayerNearPlacedPosition_ReturnsTrue()
	{
		// Arrange
		var logger = createInitializedLogger();
		playerPosField.SetValue(logger, new Vector2(2.0f, 3.0f));
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(2.0f, 3.0f));

		// Act
		bool activating = logger.IsActivating();

		// Assert
		Assert.True(activating);
	}

	[Fact]
	public void CleanUp_IncrementsCounterAndSendsSetDetectorRpc()
	{
		// Arrange
		var logger = createInitializedLogger();
		consoleSystemField.SetValue(logger, null);
		playerPosField.SetValue(logger, new Vector2(1.5f, 2.5f));
		this.context.ResetRpcBuffers();

		// Act
		logger.CleanUp();

		// Assert
		Assert.Equal(1, (int)detectorCounterField.GetValue(logger)!);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal([(byte)LoggerRole.RpcType.SetDetector, (byte)1], this.context.WrittenBytes);
		Assert.Equal([1.5f, 2.5f], this.context.WrittenFloats);
	}

	[Fact]
	public void RpcOps_WhenSetDetectorForSelf_DoesNotAddRemoteDetector()
	{
		// Arrange
		var logger = createInitializedLogger();
		ExtremeRoleManager.GameRole[1] = logger;
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)LoggerRole.RpcType.SetDetector)
			.Returns((byte)1);
		reader.Setup(r => r.ReadInt32()).Returns(1);
		reader.SetupSequence(r => r.ReadSingle()).Returns(1f).Returns(2f);

		// Act
		LoggerRole.RpcOps(reader.Object);

		// Assert
		var remoteMap = (Dictionary<int, GameObject>)remoteDetectorMapField.GetValue(logger)!;
		Assert.Empty(remoteMap);
	}

	[Fact]
	public void RpcOps_WhenRemoveDetectorForMissingRole_DoesNotModifyRemoteMap()
	{
		// Arrange
		var logger = createInitializedLogger();
		var remoteMap = (Dictionary<int, GameObject>)remoteDetectorMapField.GetValue(logger)!;
		remoteMap[5] = new Mock<GameObject>(IntPtr.Zero).Object;
		Mock<MessageReader> reader = new();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)LoggerRole.RpcType.RemoveDetector)
			.Returns((byte)99);

		// Act
		LoggerRole.RpcOps(reader.Object);

		// Assert
		Assert.Contains(5, remoteMap.Keys);
	}

	[Fact]
	public void OnRpcRemoveDetector_RemovesExistingRemoteDetectorAndDestroysObject()
	{
		// Arrange
		var logger = createInitializedLogger();
		Mock<GameObject> remoteGo = new(IntPtr.Zero);
		var remoteMap = (Dictionary<int, GameObject>)remoteDetectorMapField.GetValue(logger)!;
		remoteMap[5] = remoteGo.Object;

		// Act
		logger.OnRpcRemoveDetector(5);

		// Assert
		Assert.Empty(remoteMap);
		this.destroyHelperMock.Verify(d => d.Invoke(remoteGo.Object), Times.Once);
	}

	[Fact]
	public void DetectorBehavior_PropertiesAndCanUse_ReturnExpectedValues()
	{
		// Arrange
		var logger = createInitializedLogger();
		var detector = createDetector(logger, 3, Vector3.zero);

		// Act
		bool canUse = detector.CanUse(this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.True(canUse);
		Assert.Equal(0.0f, detector.CoolTime);
		Assert.True(detector.IsCheckWall);
	}

	[Fact]
	public void Update_WhenPlayerPassesNearDetector_AddsPassLog()
	{
		// Arrange
		var logger = createInitializedLogger();
		var detector = createDetector(logger, 3, Vector3.zero);
		((List<LoggerRole.DetectorBehavior>)activeDetectorsField.GetValue(logger)!).Add(detector);

		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("Passer");
		this.context.LocalPlayerInfoMock.SetupGet(d => d.DefaultOutfit).Returns(outfit.Object);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(0.5f, 0.5f));
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		setupEmptyShipSystems();

		// Act
		logger.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Single(detector.Logs);
		Assert.Contains("LoggerLogPlayerPass", detector.Logs[0]);
	}

	[Fact]
	public void Update_WhenCommsSabotageStarts_AddsNoDataLog()
	{
		// Arrange
		var logger = createInitializedLogger();
		var detector = createDetector(logger, 3, Vector3.zero);
		((List<LoggerRole.DetectorBehavior>)activeDetectorsField.GetValue(logger)!).Add(detector);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(20f, 20f));
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		setupEmptyShipSystems();
		this.hasTaskHelperMock.Setup(h => h.Invoke<IHudOverrideTask>(It.IsAny<PlayerControl>())).Returns(true);

		// Act
		logger.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Single(detector.Logs);
		Assert.Contains("LoggerLogNoData", detector.Logs[0]);
	}

	[Fact]
	public void AddSabotageLogAll_AddsSabotageLogToActiveDetectors()
	{
		// Arrange
		var logger = createInitializedLogger();
		var detector = createDetector(logger, 3, Vector3.zero);
		((List<LoggerRole.DetectorBehavior>)activeDetectorsField.GetValue(logger)!).Add(detector);
		// Note: SabotageSystemType does not implement ISystemType in MockedAmongUs and TryCast is non-virtual,
		// so invoke addSabotageLogAll directly to verify the sabotage log entry behavior.
		MethodInfo addSabotageMethod = typeof(LoggerRole)
			.GetMethod("addSabotageLogAll", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		addSabotageMethod.Invoke(logger, null);

		// Assert
		Assert.Single(detector.Logs);
		Assert.Contains("LoggerLogSabotage", detector.Logs[0]);
	}

	[Fact]
	public void ResetOnMeetingStart_AggregatesActiveAndArchivedLogs_AndClearsDetectorState()
	{
		// Arrange
		var logger = createInitializedLogger();
		var archivedList = (List<LoggerRole.DetectorData>)archivedLogsField.GetValue(logger)!;
		var archivedData = new LoggerRole.DetectorData(1);
		archivedData.Logs.Add("Archived Log Entry");
		archivedList.Add(archivedData);

		var detector = createDetector(logger, 2, Vector3.zero);
		detector.Logs.Add("Active Log Entry");
		((List<LoggerRole.DetectorBehavior>)activeDetectorsField.GetValue(logger)!).Add(detector);

		// Act
		logger.ResetOnMeetingStart();

		// Assert
		Assert.Empty(archivedList);
		Assert.Empty(detector.Logs);
		Assert.True(MeetingReporter.Instance.HasChatReport);
		var reports = (Queue<ExtremeRoles.Module.Interface.IStringSerializer>)chatReportField.GetValue(MeetingReporter.Instance)!;
		string text = reports.Peek().ToString()!;
		Assert.Contains("Archived Log Entry", text);
		Assert.Contains("Active Log Entry", text);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenDetectorHasNoLogs_ReportsLogNone()
	{
		// Arrange
		var logger = createInitializedLogger();
		var detector = createDetector(logger, 2, Vector3.zero);
		((List<LoggerRole.DetectorBehavior>)activeDetectorsField.GetValue(logger)!).Add(detector);

		// Act
		logger.ResetOnMeetingStart();

		// Assert
		Assert.True(MeetingReporter.Instance.HasChatReport);
		var reports = (Queue<ExtremeRoles.Module.Interface.IStringSerializer>)chatReportField.GetValue(MeetingReporter.Instance)!;
		Assert.Contains("LoggerLogNone", reports.Peek().ToString()!);
	}

	[Fact]
	public void DetectorBehavior_Use_ArchivesLogsAndRemovesActiveDetector()
	{
		// Arrange
		var logger = createInitializedLogger();
		var detector = createDetector(logger, 1, Vector3.zero);
		detector.Logs.Add("Test Event");
		var activeList = (List<LoggerRole.DetectorBehavior>)activeDetectorsField.GetValue(logger)!;
		activeList.Add(detector);

		// Act
		detector.Use();

		// Assert
		Assert.DoesNotContain(detector, activeList);
		var archivedList = (List<LoggerRole.DetectorData>)archivedLogsField.GetValue(logger)!;
		Assert.Single(archivedList);
		Assert.Equal(1, archivedList[0].IndexNumber);
		Assert.Equal(["Test Event"], archivedList[0].Logs);
	}

	[Fact]
	public void OnDetectorCollected_WhenButtonExists_RestoresAbilityCountAndSendsRemoveRpc()
	{
		// Arrange
		var logger = createInitializedLogger();
		logger.CreateAbility();
		var detector = createDetector(logger, 3, Vector3.zero);
		((List<LoggerRole.DetectorBehavior>)activeDetectorsField.GetValue(logger)!).Add(detector);
		var countBehavior = (ICountBehavior)logger.Button!.Behavior;
		int beforeCount = countBehavior.AbilityCount;
		this.context.ResetRpcBuffers();

		// Act
		logger.OnDetectorCollected(detector, new LoggerRole.DetectorData(3, detector.Logs));

		// Assert
		Assert.Equal(beforeCount + 1, countBehavior.AbilityCount);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal([(byte)LoggerRole.RpcType.RemoveDetector, (byte)1], this.context.WrittenBytes);
	}

	private static LoggerRole createInitializedLogger()
	{
		var logger = new LoggerRole();
		logger.CreateRoleAllOption();
		logger.Initialize();
		return logger;
	}

	private static LoggerRole.DetectorBehavior createDetector(LoggerRole owner, int index, Vector3 pos)
	{
		Mock<Transform> tf = new(IntPtr.Zero);
		tf.SetupGet(t => t.position).Returns(pos);
		Mock<GameObject> go = new(IntPtr.Zero);
		go.SetupGet(g => g.transform).Returns(tf.Object);
		return new LoggerRole.DetectorBehavior(owner, index, go.Object);
	}

	private void setupEmptyShipSystems()
	{
		Mock<Il2CppSystem.Collections.Generic.Dictionary<SystemTypes, ISystemType>> sysDict = new(IntPtr.Zero);
		ISystemType dummySys = null!;
		sysDict.Setup(d => d.TryGetValue(It.IsAny<SystemTypes>(), out dummySys)).Returns(false);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.Systems).Returns(sysDict.Object);
		this.context.SetShipStatus(ship.Object);
	}
}
