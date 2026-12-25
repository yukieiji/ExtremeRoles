using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using BepInEx.Unity.IL2CPP.Utils;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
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

	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;
	private readonly MockRoleBehaviourGetTempPlayerListHelper? previousGetTempPlayerListHelper;
	private readonly MockGameManagerget_InstanceHelper? previousGameManagerHelper;

	public BomberTests()
	{
		this.previousGetTempPlayerListHelper = MockRoleBehaviourGetTempPlayerListHelper.Instance;
		this.previousGameManagerHelper = MockGameManagerget_InstanceHelper.Instance;
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedAssetBundle(
			"ExtremeRoles.Resources.bomb.asset",
			new Mock<Sprite>(IntPtr.Zero).Object);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		Mock<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>> killDist = new(IntPtr.Zero);
		killDist.SetupGet(a => a[0]).Returns(1.0f);
		killDist.SetupGet(a => a[1]).Returns(1.8f);
		killDist.SetupGet(a => a[2]).Returns(2.5f);
		Mock<AmongUs.GameOptions.IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetFloatArray(AmongUs.GameOptions.FloatArrayOptionNames.KillDistances)).Returns(killDist.Object);
		Mock<LogicOptions> logicOpts = new(IntPtr.Zero);
		logicOpts.SetupGet(l => l.currentGameOptions).Returns(opts.Object);
		Mock<GameManager> gm = new(IntPtr.Zero);
		gm.SetupGet(g => g.LogicOptions).Returns(logicOpts.Object);
		Mock<MockGameManagerget_InstanceHelper> gmHelper = new();
		gmHelper.Setup(h => h.Invoke()).Returns(gm.Object);
		MockGameManagerget_InstanceHelper.Instance = gmHelper.Object;
	}

	public void Dispose()
	{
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
	public void AbilityFlow_SetsChecksClearsAndEnqueuesBombTarget()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.5f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		Mock<MockRoleBehaviourGetTempPlayerListHelper> tempHelper = new();
		tempHelper.Setup(h => h.Invoke()).Returns(RoleTestContext.CreateIl2CppListMock(p2.Object).Object);
		MockRoleBehaviourGetTempPlayerListHelper.Instance = tempHelper.Object;
		this.context.LocalRoleBehaviourMock
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock(p2.Object).Object);

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		bool checkInRange = role.CheckAbility();
		role.CleanUp();
		Queue<byte> queue = (Queue<byte>)bombQueueField.GetValue(role)!;
		bool queued = queue.Contains(2);
		role.ForceCleanUp();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(checkInRange);
		Assert.True(queued);
	}

	[Fact]
	public void Update_WhenTimerExpires_ExplodesTargetAndNearbyCrewAndStartsCoroutine()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		ExtremeRoleManager.GameRole[1] = role;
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
		Assert.Empty(queue);
		Assert.True(this.context.StartRpcCallCount >= 2);
		Assert.Equal(1, coroutineCalls);
	}

	[Fact]
	public void Update_CoversEarlyExitBranches()
	{
		// Arrange
		Bomber role = createInitializedBomber();
		this.context.ResetRpcBuffers();

		// Act - empty queue
		role.Update(this.context.LocalPlayerMock.Object);

		// Act - non-task phase
		Queue<byte> queue = (Queue<byte>)bombQueueField.GetValue(role)!;
		queue.Enqueue(2);
		this.context.SetProgressState(GameProgressSystem.Progress.None);
		role.Update(this.context.LocalPlayerMock.Object);

		// Act - positive timer
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		timerField.SetValue(role, 50.0f);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Single(queue);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	private static Bomber createInitializedBomber()
	{
		Bomber role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
