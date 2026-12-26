using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using BepInEx.Unity.IL2CPP.Utils;
using Hazel;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.OnemanMeetingSystem;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;
using ExtremeRoles.Roles.Solo.Neutral.Missionary;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MissionaryTests : IDisposable
{
	private static readonly FieldInfo timerField = typeof(MissionaryRole)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo lambField = typeof(MissionaryRole)
		.GetField("lamb", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo onemanMeetingField = typeof(OnemanMeetingSystemManager)
		.GetField("meeting", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;

	public MissionaryTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedSprite(ObjectPath.MissionaryPropagate);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Missionary);
		MissionaryRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<MissionaryRole.MissionaryOption, bool>(MissionaryRole.MissionaryOption.TellDeparture));
		Assert.Equal(1.2f, role.Loader.GetValue<MissionaryRole.MissionaryOption, float>(MissionaryRole.MissionaryOption.PropagateRange), 2);
		Assert.False(role.Loader.GetValue<MissionaryRole.MissionaryOption, bool>(MissionaryRole.MissionaryOption.IsUseSolemnJudgment));
	}

	[Fact]
	public void Initialize_InitializesStatusAndAbilityHandler()
	{
		// Arrange
		MissionaryRole role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.IsType<MissionaryStatus>(role.Status);
		Assert.IsType<MissionaryAbility>(role.AbilityClass);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetInRange_ReturnsTrue()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetAlreadyLamb_ReturnsFalse()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		List<PlayerControl> lamb = (List<PlayerControl>)lambField.GetValue(role)!;
		lamb.Add(p2.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_PropagatesTargetAndAddsCrossTag()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.targetPlayer = p2.Object;

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		Assert.Contains("×", tag);
	}

	[Fact]
	public void UseAbility_WhenJudgementTarget_KillsImmediatelyAndRemovesMark()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		MissionaryStatus status = (MissionaryStatus)role.Status!;
		status.AddJudgementTarget(2);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Judged", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		role.targetPlayer = p2.Object;
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.False(status.ContainsJudgementTarget(2));
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)2, (byte)2, byte.MaxValue], this.context.WrittenBytes);
	}

	[Fact]
	public void GetRolePlayerNameTag_WhenJudgementTarget_ReturnsStarTag()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		MissionaryStatus status = (MissionaryStatus)role.Status!;
		status.AddJudgementTarget(2);

		// Act
		string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.Contains("★", tag);
	}

	[Fact]
	public void UseAbility_WhenTargetNull_ReturnsFalse()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenTargetInvincible_ReturnsFalse()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		Monika targetRole = new();
		targetRole.CreateRoleAllOption();
		this.context.SetOptionSelection(targetRole.Loader, Monika.Ops.CanSeeTrash, 1);
		Mock<AmongUs.GameOptions.NormalGameOptionsV12> normalOpt = new(IntPtr.Zero);
		normalOpt.SetupGet(o => o.NumEmergencyMeetings).Returns(1);
		Mock<GameOptionsManager> optMgr = new(IntPtr.Zero);
		optMgr.SetupGet(m => m.currentNormalGameOptions).Returns(normalOpt.Object);
		optMgr.SetupGet(m => m.CurrentGameOptions).Returns(GameOptionsManager.Instance.CurrentGameOptions);
		Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
		optHelper.Setup(h => h.Invoke()).Returns(optMgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;
		targetRole.Initialize();
		ExtremeRoleManager.GameRole[2] = targetRole;
		MonikaTrashSystem trashSystem = ExtremeSystemTypeManager.Instance.CreateOrGet(
			ExtremeSystemType.MonikaTrashSystem,
			() => new MonikaTrashSystem(true));
		Mock<MessageReader> trashReader = new();
		trashReader.SetupSequence(r => r.ReadByte())
			.Returns((byte)MonikaTrashSystem.Ops.AddTrash)
			.Returns((byte)1);
		trashSystem.UpdateSystem(this.context.LocalPlayerMock.Object, trashReader.Object);

		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Shielded", Vector3.zero, false, false);
		role.targetPlayer = p2.Object;

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void Update_WhenTimerExpires_TriggersDepartureRpcAndCoroutine()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Lamb", Vector3.zero, false, false);
		List<PlayerControl> lamb = (List<PlayerControl>)lambField.GetValue(role)!;
		lamb.Add(p2.Object);
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();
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
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				SendOption.Reliable,
				-1),
			Times.Once);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ReplaceDeadReason,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Contains((byte)ExtremeShipStatus.PlayerStatus.Departure, this.context.WrittenBytes);
		Assert.Equal(1, coroutineCalls);
	}

	[Fact]
	public void Update_WhenTellDepartureFalse_SendsRpcWithoutStartingCoroutine()
	{
		// Arrange
		MissionaryRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, MissionaryRole.MissionaryOption.TellDeparture, 0);
		role.Initialize();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Lamb", Vector3.zero, false, false);
		List<PlayerControl> lamb = (List<PlayerControl>)lambField.GetValue(role)!;
		lamb.Add(p2.Object);
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();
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
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				SendOption.Reliable,
				-1),
			Times.Once);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ReplaceDeadReason,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal(0, coroutineCalls);
	}

	[Fact]
	public void Update_WhenLambEmpty_DoesNotSendRpc()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenOnemanMeetingActive_DoesNotSendRpc()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Lamb", Vector3.zero, false, false);
		List<PlayerControl> lamb = (List<PlayerControl>)lambField.GetValue(role)!;
		lamb.Add(p2.Object);
		timerField.SetValue(role, 0.0f);
		OnemanMeetingSystemManager manager = OnemanMeetingSystemManager.CreateOrGet();
		Mock<IOnemanMeeting> meetingMock = new();
		onemanMeetingField.SetValue(manager, meetingMock.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenAllLambsInvalid_ClearsLambAndDoesNotSendRpc()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		var (deadLamb, _) = RoleTestContext.CreatePlayerMock(2, "DeadLamb", Vector3.zero, true, false);
		List<PlayerControl> lamb = (List<PlayerControl>)lambField.GetValue(role)!;
		lamb.Add(deadLamb.Object);
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(lamb);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void ResetOnMeetingStart_RemovesDeadJudgementTargets()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		MissionaryStatus status = (MissionaryStatus)role.Status!;
		status.AddJudgementTarget(2);
		status.AddJudgementTarget(3);
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var (_, aliveInfo) = RoleTestContext.CreatePlayerMock(3, "Alive", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object, aliveInfo.Object);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.False(status.ContainsJudgementTarget(2));
		Assert.True(status.ContainsJudgementTarget(3));
	}

	[Fact]
	public void ResetOnMeetingEnd_RemovesExiledJudgementTarget()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		MissionaryStatus status = (MissionaryStatus)role.Status!;
		status.AddJudgementTarget(3);
		var (_, exiledInfo) = RoleTestContext.CreatePlayerMock(3, "Exiled", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, exiledInfo.Object);

		// Act
		role.ResetOnMeetingEnd(exiledInfo.Object);

		// Assert
		Assert.False(status.ContainsJudgementTarget(3));
	}

	[Fact]
	public void IsSameTeam_WithSameControlId_ReturnsTrue()
	{
		// Arrange
		MissionaryRole self = createInitializedMissionary();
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
		MissionaryRole self = createInitializedMissionary();
		self.SetControlId(1);
		MissionaryRole other = createInitializedMissionary();
		other.SetControlId(2);

		// Act
		bool sameTeam = self.IsSameTeam(other);

		// Assert
		Assert.False(sameTeam);
	}

	private static MissionaryRole createInitializedMissionary()
	{
		MissionaryRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
