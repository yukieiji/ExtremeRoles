using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using AmongUs.GameOptions;
using Hazel;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate.CatPilgrim;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate.CatPilgrim;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CatPilgrimAbilityHandlerTests : IDisposable
{
	private delegate void CleanDeadBodyOrig(byte targetId);
	private delegate void CleanDeadBodyHook(CleanDeadBodyOrig orig, byte targetId);

	private readonly Mock<PlayerControl> localPlayerMock;
	private readonly Mock<NetworkedPlayerInfo> localDataMock;
	private readonly MockPlayerControlget_LocalPlayerHelper? prevLocalPlayerHelper;
	private readonly Hook cleanDeadBodyHook;
	private int cleanDeadBodyCallCount;

	public CatPilgrimAbilityHandlerTests()
	{
		this.prevLocalPlayerHelper = MockPlayerControlget_LocalPlayerHelper.Instance;

		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupObjectImplicitHelpers();
		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();
		MockSetupHelper.SetupOptionManager();
		MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();

		ExtremeGameModeManager.Create(GameModes.Normal);

		var shipStateField = typeof(ExtremeRolesPlugin).GetField(
			"<ShipState>k__BackingField",
			BindingFlags.NonPublic | BindingFlags.Static);
		shipStateField?.SetValue(null, new ExtremeShipStatus());

		this.localPlayerMock = MockSetupHelper.SetupPlayerControlMocks();
		this.localPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)1);
		this.localPlayerMock.SetupGet(p => p.NetId).Returns(100u);
		this.localPlayerMock.SetupGet(p => p.CanMove).Returns(true);
		this.localPlayerMock.SetupProperty(p => p.killTimer);

		this.localDataMock = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		this.localDataMock.SetupGet(d => d.PlayerId).Returns((byte)1);
		this.localDataMock.SetupGet(d => d.IsDead).Returns(false);
		this.localDataMock.SetupGet(d => d.Disconnected).Returns(false);
		this.localDataMock.SetupGet(d => d.Object).Returns(this.localPlayerMock.Object);
		this.localPlayerMock.SetupGet(p => p.Data).Returns(this.localDataMock.Object);

		ExtremeRoleManager.GameRole.Clear();

		var cleanTarget = typeof(RPCOperator).GetMethod(
			nameof(RPCOperator.CleanDeadBody),
			BindingFlags.Public | BindingFlags.Static)!;
		this.cleanDeadBodyHook = new Hook(
			cleanTarget,
			new CleanDeadBodyHook((orig, targetId) =>
			{
				this.cleanDeadBodyCallCount++;
			}));
	}

	public void Dispose()
	{
		this.cleanDeadBodyHook.Dispose();
		ExtremeRoleManager.GameRole.Clear();
		MockPlayerControlget_LocalPlayerHelper.Instance = this.prevLocalPlayerHelper;
	}

	private static CatPilgrimConfig createConfig(
		float awakeTaskGage,
		float abilityAwakeTaskGage,
		float activeTime,
		int maxKillCount,
		bool reviveHasOtherVision)
	{
		return new CatPilgrimConfig(
			AwakeTaskGage: awakeTaskGage,
			AbilityAwakeTaskGage: abilityAwakeTaskGage,
			ReviveDelayTime: 10.0f,
			ActiveTime: activeTime,
			MoveSpeed: 2.0f,
			MaxKillCount: maxKillCount,
			KillRange: 0,
			AwakeHasOtherVision: true,
			ReviveHasOtherVision: reviveHasOtherVision,
			ReviveVision: 3.0f,
			ReviveApplyEnvironmentVisionEffect: false);
	}

	[Fact]
	public void OnRevive_WhenLocalPlayerIsKiller_ResetsKillTimerToReadyCooldown()
	{
		// Arrange
		var localRole = new SpecialImpostor();
		localRole.CreateRoleAllOption();
		localRole.Initialize();
		ExtremeRoleManager.GameRole[(byte)1] = localRole;
		this.localPlayerMock.Object.killTimer = 25.0f;

		var config = createConfig(0.5f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);

		var revivedMock = new Mock<PlayerControl>(IntPtr.Zero);
		revivedMock.SetupGet(p => p.PlayerId).Returns((byte)2);
		var catRole = new CatPilgrimRole();

		// Act
		handler.OnRevive(revivedMock.Object, catRole);

		// Assert
		Assert.Equal(CatPilgrimAbilityHandler.ReadyCooldown, this.localPlayerMock.Object.killTimer);
		Assert.Equal(RevivePhase.Haunting, status.Phase);
	}

	[Fact]
	public void OnRevive_WhenLocalPlayerIsCatPilgrim_AppliesSpeedKillAndVisionSettings()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 2, true);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);

		var catRole = new CatPilgrimRole();
		ExtremeRoleManager.GameRole[(byte)1] = catRole;

		// Act
		handler.OnRevive(this.localPlayerMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Haunting, status.Phase);
		Assert.True(catRole.HasOtherKillCool);
		Assert.Equal(CatPilgrimAbilityHandler.ReadyCooldown, catRole.KillCoolTime);
		Assert.True(catRole.HasOtherKillRange);
		Assert.Equal(0, catRole.KillRange);
		Assert.True(catRole.HasOtherVision);
		Assert.Equal(3.0f, catRole.Vision);
		Assert.False(catRole.IsApplyEnvironmentVision);
		Assert.True(speedSystem.TryGetSpeed((byte)1, out float speed));
		Assert.Equal(2.0f, speed);
	}

	[Fact]
	public void OnPlayerKilled_WhenBeforeAbilityAwake_ConsumesRole()
	{
		// Arrange
		var config = createConfig(0.5f, 0.7f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);
		var catRole = new CatPilgrimRole();

		var otherMock = new Mock<PlayerControl>(IntPtr.Zero);
		otherMock.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		handler.OnPlayerKilled(otherMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
	}

	[Fact]
	public void OnPlayerKilled_WhenReadyForOtherPlayer_TransitionsToWaitingToRevive()
	{
		// Arrange
		var config = createConfig(0.5f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);
		var catRole = new CatPilgrimRole();

		var otherMock = new Mock<PlayerControl>(IntPtr.Zero);
		otherMock.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		handler.OnPlayerKilled(otherMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.WaitingToRevive, status.Phase);
		Assert.Equal(1, this.cleanDeadBodyCallCount);
	}

	[Fact]
	public void OnPlayerExiled_WhenWaitingToRevive_ConsumesRoleAndClearsSpeed()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);
		var catRole = new CatPilgrimRole();

		// Act
		handler.OnPlayerExiled(catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
		Assert.False(speedSystem.TryGetSpeed((byte)1, out _));
	}

	[Fact]
	public void TryKillTo_WhenHauntingWithKills_ConsumesKillAndReturnsTrue()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 2, false);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		status.StartHaunting();
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);

		// Act
		bool allowed = handler.TryKillTo();

		// Assert
		Assert.True(allowed);
		Assert.Equal(1, status.RemainingKillCount);
	}

	[Fact]
	public void TryKillTo_WhenNotHaunting_ReturnsFalse()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);

		// Act
		bool allowed = handler.TryKillTo();

		// Assert
		Assert.False(allowed);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenWaitingToRevive_ConsumesRole()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);
		var catRole = new CatPilgrimRole();

		// Act
		handler.ResetOnMeetingStart(this.localPlayerMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
	}

	[Fact]
	public void AllReset_WhenHaunting_ClearsSpeedAndConsumesRole()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		status.StartHaunting();
		var speedSystem = new PlayerSpeedSystem();
		speedSystem.UpdateSelfSpeed(2.0f);
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);
		var catRole = new CatPilgrimRole();

		// Act
		handler.AllReset(this.localPlayerMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
		Assert.False(speedSystem.TryGetSpeed((byte)1, out _));
		Assert.False(catRole.HasOtherKillCool);
		Assert.False(catRole.HasOtherKillRange);
	}

	[Fact]
	public void AllReset_WhenOtherPlayerReset_DoesNotClearLocalSpeedAndConsumesRole()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		status.StartHaunting();
		var speedSystem = new PlayerSpeedSystem();
		speedSystem.UpdateSelfSpeed(2.0f);
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);
		var catRole = new CatPilgrimRole();

		var otherMock = new Mock<PlayerControl>(IntPtr.Zero);
		otherMock.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		handler.AllReset(otherMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
		Assert.True(speedSystem.TryGetSpeed((byte)1, out float speed));
		Assert.Equal(2.0f, speed);
	}

	[Fact]
	public void ResetLocalPlayerCooldowns_WhenLocalPlayerDead_DoesNotModifyKillTimer()
	{
		// Arrange
		this.localDataMock.SetupGet(d => d.IsDead).Returns(true);
		var localRole = new SpecialImpostor();
		localRole.CreateRoleAllOption();
		localRole.Initialize();
		ExtremeRoleManager.GameRole[(byte)1] = localRole;
		this.localPlayerMock.Object.killTimer = 25.0f;

		// Act
		CatPilgrimAbilityHandler.ResetLocalPlayerCooldowns();

		// Assert
		Assert.Equal(25.0f, this.localPlayerMock.Object.killTimer);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenNoPendingCleanBody_DoesNotThrowOrChangeState()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);

		// Act
		handler.ResetOnMeetingEnd();

		// Assert
		Assert.Equal(RevivePhase.Ready, status.Phase);
	}

	[Fact]
	public void CalculateHauntTimerPosition_WhenAboveThreshold_ReturnsBasePosition()
	{
		// Arrange
		Vector3 basePos = new Vector3(0.0f, -1.0f, -250.0f);

		// Act
		Vector3 result = CatPilgrimAbilityHandler.CalculateHauntTimerPosition(5.1f, basePos, 0.05f, -0.05f);

		// Assert
		Assert.Equal(basePos, result);
	}

	[Theory]
	[InlineData(5.0f)]
	[InlineData(2.5f)]
	[InlineData(0.1f)]
	public void CalculateHauntTimerPosition_WhenAtOrBelowThreshold_AppliesShakeOffset(float remainingTime)
	{
		// Arrange
		Vector3 basePos = new Vector3(0.0f, -1.0f, -250.0f);

		// Act
		Vector3 result = CatPilgrimAbilityHandler.CalculateHauntTimerPosition(remainingTime, basePos, 0.06f, -0.04f);

		// Assert
		Assert.Equal(basePos.x + 0.06f, result.x, 4);
		Assert.Equal(basePos.y - 0.04f, result.y, 4);
		Assert.Equal(basePos.z, result.z, 4);
	}
}
