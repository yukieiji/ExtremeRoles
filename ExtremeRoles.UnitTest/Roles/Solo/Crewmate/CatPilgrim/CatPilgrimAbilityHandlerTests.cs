using System;
using System.Reflection;

using AmongUs.GameOptions;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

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

	private static readonly FieldInfo pendingCleanBodyField = typeof(CatPilgrimAbilityHandler)
		.GetField("pendingCleanBodyPlayerId", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockTimeget_deltaTimeHelper? prevDeltaTimeHelper;
	private readonly Hook? cleanDeadBodyHook;
	private int cleanDeadBodyCallCount;

	public CatPilgrimAbilityHandlerTests()
	{
		this.prevDeltaTimeHelper = MockTimeget_deltaTimeHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.KillButtonMock.Setup(b => b.SetDisabled());
			this.context.SetProgressState(GameProgressSystem.Progress.Task);

			MethodInfo cleanTarget = typeof(RPCOperator).GetMethod(
				nameof(RPCOperator.CleanDeadBody),
				BindingFlags.Public | BindingFlags.Static)!;
			this.cleanDeadBodyHook = new Hook(
				cleanTarget,
				new CleanDeadBodyHook((orig, targetId) =>
				{
					this.cleanDeadBodyCallCount++;
				}));
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.cleanDeadBodyHook?.Dispose();
		MockTimeget_deltaTimeHelper.Instance = this.prevDeltaTimeHelper!;
		this.context.Dispose();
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
		this.context.LocalPlayerMock.Object.killTimer = 25.0f;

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
		Assert.Equal(CatPilgrimAbilityHandler.ReadyCooldown, this.context.LocalPlayerMock.Object.killTimer);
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
		handler.OnRevive(this.context.LocalPlayerMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Haunting, status.Phase);
		Assert.True(catRole.HasOtherKillCool);
		Assert.Equal(CatPilgrimAbilityHandler.ReadyCooldown, catRole.KillCoolTime);
		Assert.True(catRole.HasOtherKillRange);
		Assert.Equal(0, catRole.KillRange);
		Assert.True(catRole.HasOtherVision);
		Assert.Equal(3.0f, catRole.Vision);
		Assert.False(catRole.IsApplyEnvironmentVision);
		bool hasSpeed = speedSystem.TryGetSpeed((byte)1, out float speed);
		Assert.True(hasSpeed);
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
	public void OnPlayerKilled_WhenHauntingAndLocalPlayerKilled_DeactivatesHauntingAndCleansBody()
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
		catRole.HasOtherKillCool = true;
		catRole.HasOtherKillRange = true;
		this.context.SetMeetingHud(null);

		// Act
		handler.OnPlayerKilled(this.context.LocalPlayerMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
		Assert.False(speedSystem.TryGetSpeed((byte)1, out _));
		Assert.False(catRole.HasOtherKillCool);
		Assert.False(catRole.HasOtherKillRange);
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
	public void TryKillTo_WhenHauntingWithMultipleKills_ConsumesKillAndLeavesButtonEnabled()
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
		this.context.KillButtonMock.Verify(b => b.SetDisabled(), Times.Never);
	}

	[Fact]
	public void TryKillTo_WhenLastKillConsumed_DisablesKillButton()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		status.StartHaunting();
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);

		// Act
		bool allowed = handler.TryKillTo();

		// Assert
		Assert.True(allowed);
		Assert.Equal(0, status.RemainingKillCount);
		this.context.KillButtonMock.Verify(b => b.SetDisabled(), Times.Once);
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
	public void Update_WhenHauntingAndTimerExpires_ConsumesRoleDeactivatesHauntingAndSendsRpcs()
	{
		// Arrange
		Mock<MockTimeget_deltaTimeHelper> deltaMock = new();
		deltaMock.Setup(x => x.Invoke()).Returns(15.0f);
		MockTimeget_deltaTimeHelper.Instance = deltaMock.Object;

		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		status.StartWaitingToRevive();
		status.StartHaunting();
		var speedSystem = new PlayerSpeedSystem();
		speedSystem.UpdateSelfSpeed(2.0f);
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);
		var catRole = new CatPilgrimRole();
		catRole.HasOtherKillCool = true;
		catRole.HasOtherKillRange = true;
		this.context.ResetRpcBuffers();

		// Act
		handler.Update(this.context.LocalPlayerMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
		Assert.False(speedSystem.TryGetSpeed((byte)1, out _));
		Assert.False(catRole.HasOtherKillCool);
		Assert.False(catRole.HasOtherKillRange);
		Assert.Contains((byte)ExtremeShipStatus.PlayerStatus.Dead, this.context.WrittenBytes);
		Assert.True(this.context.StartRpcCallCount >= 2);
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
		handler.ResetOnMeetingStart(this.context.LocalPlayerMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenHauntingAndLocalAlive_SetsPendingCleanBodyAndSendsRpcs()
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
		this.context.ResetRpcBuffers();

		// Act
		handler.ResetOnMeetingStart(this.context.LocalPlayerMock.Object, catRole);

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
		Assert.False(speedSystem.TryGetSpeed((byte)1, out _));
		Assert.Equal((byte)1, (byte?)pendingCleanBodyField.GetValue(handler));
		Assert.Contains((byte)ExtremeShipStatus.PlayerStatus.Dead, this.context.WrittenBytes);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenPendingCleanBodySet_ClearsPendingCleanBody()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1, false);
		var status = new CatPilgrimStatusModel(config);
		var speedSystem = new PlayerSpeedSystem();
		var handler = new CatPilgrimAbilityHandler(status, speedSystem);
		pendingCleanBodyField.SetValue(handler, (byte)1);

		// Act
		handler.ResetOnMeetingEnd();

		// Assert
		Assert.Null(pendingCleanBodyField.GetValue(handler));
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
		handler.AllReset(this.context.LocalPlayerMock.Object, catRole);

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
		bool hasSpeed = speedSystem.TryGetSpeed((byte)1, out float speed);
		Assert.True(hasSpeed);
		Assert.Equal(2.0f, speed);
	}

	[Fact]
	public void ResetLocalPlayerCooldowns_WhenLocalPlayerDead_DoesNotModifyKillTimer()
	{
		// Arrange
		this.context.LocalPlayerInfoMock.SetupGet(d => d.IsDead).Returns(true);
		var localRole = new SpecialImpostor();
		localRole.CreateRoleAllOption();
		localRole.Initialize();
		ExtremeRoleManager.GameRole[(byte)1] = localRole;
		this.context.LocalPlayerMock.Object.killTimer = 25.0f;

		// Act
		CatPilgrimAbilityHandler.ResetLocalPlayerCooldowns();

		// Assert
		Assert.Equal(25.0f, this.context.LocalPlayerMock.Object.killTimer);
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
