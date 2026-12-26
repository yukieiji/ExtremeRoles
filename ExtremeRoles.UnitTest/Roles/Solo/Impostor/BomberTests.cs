using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MonoMod.RuntimeDetour;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;

using PlayerStatus = ExtremeRoles.Module.ExtremeShipStatus.ExtremeShipStatus.PlayerStatus;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BomberTests : IDisposable
{
	private static readonly FieldInfo timerField = typeof(Bomber)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo bombQueueField = typeof(Bomber)
		.GetField("bombPlayerId", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo bombSettingPlayerField = typeof(Bomber)
		.GetField("bombSettingPlayer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo tellTextField = typeof(Bomber)
		.GetField("tellText", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;
	private readonly MockRoleBehaviourGetTempPlayerListHelper? previousGetTempPlayerListHelper;
	private readonly MockGameManagerget_InstanceHelper? previousGameManagerHelper;
	private readonly MockRandomRandomRangeHelper2? previousRandomRangeIntHelper;

	public BomberTests()
	{
		this.previousGetTempPlayerListHelper = MockRoleBehaviourGetTempPlayerListHelper.Instance;
		this.previousGameManagerHelper = MockGameManagerget_InstanceHelper.Instance;
		this.previousRandomRangeIntHelper = MockRandomRandomRangeHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedAssetBundle(
				"ExtremeRoles.Resources.bomb.asset",
				new Mock<Sprite>(IntPtr.Zero).Object);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);

			Mock<Il2CppStructArray<float>> killDist = new(IntPtr.Zero);
			killDist.SetupGet(a => a[0]).Returns(1.0f);
			killDist.SetupGet(a => a[1]).Returns(1.8f);
			killDist.SetupGet(a => a[2]).Returns(2.5f);
			Mock<IGameOptions> opts = new(IntPtr.Zero);
			opts.Setup(o => o.GetFloatArray(FloatArrayOptionNames.KillDistances)).Returns(killDist.Object);
			Mock<LogicOptions> logicOpts = new(IntPtr.Zero);
			logicOpts.SetupGet(l => l.currentGameOptions).Returns(opts.Object);
			Mock<GameManager> gm = new(IntPtr.Zero);
			gm.SetupGet(g => g.LogicOptions).Returns(logicOpts.Object);
			Mock<MockGameManagerget_InstanceHelper> gmHelper = new();
			gmHelper.Setup(h => h.Invoke()).Returns(gm.Object);
			MockGameManagerget_InstanceHelper.Instance = gmHelper.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockRandomRandomRangeHelper2.Instance = this.previousRandomRangeIntHelper!;
		MockGameManagerget_InstanceHelper.Instance = this.previousGameManagerHelper!;
		MockRoleBehaviourGetTempPlayerListHelper.Instance = this.previousGetTempPlayerListHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Bomber);
		Bomber role = createInitializedBomber();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetInKillRange_ReturnsTrue()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		var (p2, _) = setupTargetInRange(2);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
		Assert.NotNull(p2.Object);
	}

	[Fact]
	public void IsAbilityUse_WhenNoTargetInKillRange_ReturnsFalse()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		Mock<MockRoleBehaviourGetTempPlayerListHelper> tempHelper = new();
		tempHelper.Setup(h => h.Invoke()).Returns(RoleTestContext.CreateIl2CppListMock<PlayerControl>().Object);
		MockRoleBehaviourGetTempPlayerListHelper.Instance = tempHelper.Object;
		this.context.LocalRoleBehaviourMock
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock<PlayerControl>().Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_SetsBombSettingPlayer()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		var (p2, _) = setupTargetInRange(2);
		role.IsAbilityUse();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Same(p2.Object, bombSettingPlayerField.GetValue(role));
	}

	[Fact]
	public void CheckAbility_WhenBombSettingPlayerInRange_ReturnsTrue()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		var (p2, _) = setupTargetInRange(2);
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		bool inRange = role.CheckAbility();

		// Assert
		Assert.True(inRange);
		Assert.Same(p2.Object, bombSettingPlayerField.GetValue(role));
	}

	[Fact]
	public void CleanUp_EnqueuesBombTargetAndClearsSettingPlayer()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		setupTargetInRange(2);
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		role.CleanUp();

		// Assert
		Queue<byte> queue = (Queue<byte>)bombQueueField.GetValue(role)!;
		Assert.Contains((byte)2, queue);
		Assert.Null(bombSettingPlayerField.GetValue(role));
	}

	[Fact]
	public void ForceCleanUp_ClearsSettingPlayerWithoutEnqueuing()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		setupTargetInRange(2);
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		role.ForceCleanUp();

		// Assert
		Queue<byte> queue = (Queue<byte>)bombQueueField.GetValue(role)!;
		Assert.Empty(queue);
		Assert.Null(bombSettingPlayerField.GetValue(role));
	}

	[Fact]
	public void ResetOnMeetingStart_WhenTellTextExists_DeactivatesTellText()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		Mock<GameObject> go = new(IntPtr.Zero);
		Mock<TextMeshPro> text = new(IntPtr.Zero);
		text.SetupGet(t => t.gameObject).Returns(go.Object);
		tellTextField.SetValue(role, text.Object);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		go.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void Update_WhenTimerExpires_ExplodesTargetAndNearbyCrewWithExpectedRpcs()
	{
		// Arrange
		Mock<MockRandomRandomRangeHelper2> rngInt = new();
		rngInt.Setup(r => r.Invoke(It.IsAny<int>(), It.IsAny<int>())).Returns(0);
		MockRandomRandomRangeHelper2.Instance = rngInt.Object;

		Bomber role = createInitializedBomber();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(100f, 100f));
		var (carrier, carrierInfo) = RoleTestContext.CreatePlayerMock(2, "Carrier", Vector3.zero, false, false);
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(3, "Victim", new Vector3(0.5f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		PlayerCache.AddPlayerControl(carrier.Object);
		PlayerCache.AddPlayerControl(victim.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, carrierInfo.Object, victimInfo.Object);
		Queue<byte> queue = (Queue<byte>)bombQueueField.GetValue(role)!;
		queue.Enqueue(2);
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		int coroutineCalls = 0;
		MethodInfo startCoroutineMethod = typeof(MonoBehaviourExtensions).GetMethod(
			nameof(MonoBehaviourExtensions.StartCoroutine),
			[typeof(MonoBehaviour), typeof(IEnumerator)])!;
		using Hook hook = new(
			startCoroutineMethod,
			new StartCoroutineHook((orig, self, routine) =>
			{
				coroutineCalls++;
				return null!;
			}));

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		byte[] expectedBytes =
		[
			(byte)2, (byte)3, byte.MaxValue, (byte)3, (byte)PlayerStatus.Explosion,
			(byte)2, (byte)2, byte.MaxValue, (byte)2, (byte)PlayerStatus.Explosion,
		];
		Assert.Empty(queue);
		Assert.Equal(4, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.Equal(1, coroutineCalls);
	}

	[Fact]
	public void Update_WhenQueueEmpty_DoesNotSendRpc()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenNotTaskPhase_DoesNotSendRpcOrDequeue()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		Queue<byte> queue = (Queue<byte>)bombQueueField.GetValue(role)!;
		queue.Enqueue(2);
		this.context.SetProgressState(GameProgressSystem.Progress.None);
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Single(queue);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenTimerPositive_DoesNotSendRpcOrDequeue()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		Queue<byte> queue = (Queue<byte>)bombQueueField.GetValue(role)!;
		queue.Enqueue(2);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		timerField.SetValue(role, 50.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Single(queue);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	private (Mock<PlayerControl> player, Mock<NetworkedPlayerInfo> info) setupTargetInRange(byte targetId)
	{
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(targetId, "Target", new Vector3(0.5f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[targetId] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		Mock<MockRoleBehaviourGetTempPlayerListHelper> tempHelper = new();
		tempHelper.Setup(h => h.Invoke()).Returns(RoleTestContext.CreateIl2CppListMock(p2.Object).Object);
		MockRoleBehaviourGetTempPlayerListHelper.Instance = tempHelper.Object;
		this.context.LocalRoleBehaviourMock
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock(p2.Object).Object);
		return (p2, p2Info);
	}

	private static Bomber createInitializedBomber()
	{
		Bomber role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
