using System;
using System.Collections.Generic;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Combination.Entangle;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Entangle;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class EntangleAbilityHandlerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;

	public EntangleAbilityHandlerTests()
	{
		this.context = new RoleTestContext();
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		try
		{
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			Mock<MockMinigameget_InstanceHelper> minigameHelper = new();
			minigameHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
			MockMinigameget_InstanceHelper.Instance = minigameHelper.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void IsSwappablePlayer_WhenNull_ReturnsFalse()
	{
		// Act
		bool result = EntangleAbilityHandler.IsSwappablePlayer(null);

		// Assert
		Assert.False(result);
	}

	[Theory]
	[InlineData(false, false, false, false, false, true, 0f, 0f, true)]
	[InlineData(true, false, false, false, false, true, 0f, 0f, false)]
	[InlineData(false, true, false, false, false, true, 0f, 0f, false)]
	[InlineData(false, false, true, false, false, true, 0f, 0f, false)]
	[InlineData(false, false, false, true, false, true, 0f, 0f, false)]
	[InlineData(false, false, false, false, true, true, 0f, 0f, false)]
	[InlineData(false, false, false, false, false, false, 0f, 0f, false)]
	[InlineData(false, false, false, false, false, true, -25f, 40f, false)]
	public void IsSwappablePlayer_ChecksAllEligibilityConditions(
		bool isDead,
		bool disconnected,
		bool inVent,
		bool onLadder,
		bool inMovingPlat,
		bool moveable,
		float x,
		float y,
		bool expected)
	{
		// Arrange
		var (playerMock, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(x, y, 0f), isDead, disconnected);
		playerMock.SetupGet(p => p.inVent).Returns(inVent);
		playerMock.SetupGet(p => p.onLadder).Returns(onLadder);
		playerMock.SetupGet(p => p.inMovingPlat).Returns(inMovingPlat);
		playerMock.SetupGet(p => p.moveable).Returns(moveable);

		// Act
		bool result = EntangleAbilityHandler.IsSwappablePlayer(playerMock.Object);

		// Assert
		Assert.Equal(expected, result);
	}

	[Fact]
	public void GetAlivePartners_FiltersBySameControlIdAliveAndEntangleRole()
	{
		// Arrange
		var (sameAlive, _) = RoleTestContext.CreatePlayerMock(2, "SameAlive", new Vector3(2f, 2f, 0f), false, false);
		var (sameDead, _) = RoleTestContext.CreatePlayerMock(3, "SameDead", new Vector3(3f, 3f, 0f), true, false);
		var (otherGroup, _) = RoleTestContext.CreatePlayerMock(4, "OtherGroup", new Vector3(4f, 4f, 0f), false, false);
		var (otherRole, _) = RoleTestContext.CreatePlayerMock(5, "OtherRole", new Vector3(5f, 5f, 0f), false, false);
		var (sameDisconnected, _) = RoleTestContext.CreatePlayerMock(6, "Disconnected", new Vector3(6f, 6f, 0f), false, true);
		var (multiPartner, _) = RoleTestContext.CreatePlayerMock(7, "MultiPartner", new Vector3(7f, 7f, 0f), false, false);

		Buddy multi = new Buddy();
		multi.CanHasAnotherRole = true;
		multi.SetAnotherRole(EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f));

		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[4] = EntangleTestHelper.CreateInitializedRole(this.context, 20, 3, 20.0f);
		ExtremeRoleManager.GameRole[5] = new SpecialCrew();
		ExtremeRoleManager.GameRole[6] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[7] = multi;

		PlayerCache.AddPlayerControl(sameAlive.Object);
		PlayerCache.AddPlayerControl(sameDead.Object);
		PlayerCache.AddPlayerControl(otherGroup.Object);
		PlayerCache.AddPlayerControl(otherRole.Object);
		PlayerCache.AddPlayerControl(sameDisconnected.Object);
		PlayerCache.AddPlayerControl(multiPartner.Object);

		EntangleSystem system = new EntangleSystem();
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);

		// Act
		List<PlayerControl> partners = handler.GetAlivePartners(10, 1);

		// Assert
		Assert.Equal(2, partners.Count);
		Assert.Equal((byte)2, partners[0].PlayerId);
		Assert.Equal((byte)7, partners[1].PlayerId);
	}

	[Fact]
	public void IsAbilityUse_ReturnsTrueWithoutMutatingStatus()
	{
		// Arrange
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		PlayerCache.AddPlayerControl(partner.Object);
		EntangleSystem system = new EntangleSystem();
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);

		// Act
		bool usable = handler.IsAbilityUse(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.True(usable);
		Assert.False(status.HasAlivePartner);
		Assert.False(status.HasSwappablePartner);
	}

	[Fact]
	public void IsAbilityUse_WhenSelfCannotMove_ReturnsFalse()
	{
		// Arrange
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		PlayerCache.AddPlayerControl(partner.Object);
		EntangleSystem system = new EntangleSystem();
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);

		// Act
		bool usable = handler.IsAbilityUse(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.False(usable);
	}

	[Fact]
	public void IsAbilityUse_WhenRemainingCountZero_ReturnsFalse()
	{
		// Arrange
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 1, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 1, 20.0f);
		PlayerCache.AddPlayerControl(partner.Object);
		EntangleSystem system = new EntangleSystem();
		system.EnsureGroup(10, 0, 20.0f);
		EntangleStatusModel status = new EntangleStatusModel(0, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);

		// Act
		bool usable = handler.IsAbilityUse(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.False(usable);
	}

	[Fact]
	public void RefreshPartnerStatus_WhenPartnerTemporarilyBlocked_KeepsAliveTrueAndSwappableFalse()
	{
		// Arrange
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		partner.SetupGet(p => p.inVent).Returns(true);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		PlayerCache.AddPlayerControl(partner.Object);
		EntangleSystem system = new EntangleSystem();
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);

		// Act
		handler.RefreshPartnerStatus(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.True(status.HasAlivePartner);
		Assert.False(status.HasSwappablePartner);
		Assert.False(status.IsDeadAbility);
	}

	[Fact]
	public void ExecuteSwap_WithReadyPair_RequestsSwapAndCommitsOnHostWithOrderedPayload()
	{
		// Arrange
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.5f, 2.5f));
		Mock<CustomNetworkTransform> selfNet = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(selfNet.Object);
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(6.5f, 7.5f, 0f), false, false);
		partner.Setup(p => p.GetTruePosition()).Returns(new Vector2(6.5f, 7.5f));
		Mock<CustomNetworkTransform> partnerNet = new(IntPtr.Zero);
		partner.SetupGet(p => p.NetTransform).Returns(partnerNet.Object);
		PlayerCache.AddPlayerControl(partner.Object);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		EntangleSystem system = EntangleSystem.Get();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		group.Tick(20.0f);
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);
		this.context.ResetRpcBuffers();

		// Act
		bool executed = handler.ExecuteSwap(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.True(executed);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)EntangleSystem.Ops.CommitSwap, this.context.LastSentSystemBytes[1]);
		Assert.Equal((byte)1, this.context.LastSentSystemBytes[2]);
		Assert.Equal((byte)2, this.context.LastSentSystemBytes[3]);
		Assert.Equal(new[] { 1.5f, 2.5f, 6.5f, 7.5f }, this.context.LastSentSystemFloats);
		Assert.Equal(new[] { 10, 2 }, this.context.LastSentSystemPackedInts);
		selfNet.Verify(t => t.SnapTo(new Vector2(6.5f, 7.5f)), Times.Once);
		partnerNet.Verify(t => t.SnapTo(new Vector2(1.5f, 2.5f)), Times.Once);
	}

	[Fact]
	public void ExecuteSwap_WithThreeMembers_ExcludesTemporarilyBlockedPartner()
	{
		// Arrange
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1f, 1f));
		Mock<CustomNetworkTransform> selfNet = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(selfNet.Object);
		var (blocked, _) = RoleTestContext.CreatePlayerMock(2, "Blocked", new Vector3(2f, 2f, 0f), false, false);
		var (swappable, _) = RoleTestContext.CreatePlayerMock(3, "Swappable", new Vector3(9f, 8f, 0f), false, false);
		Mock<CustomNetworkTransform> swappableNet = new(IntPtr.Zero);
		swappable.SetupGet(p => p.NetTransform).Returns(swappableNet.Object);
		blocked.SetupGet(p => p.onLadder).Returns(true);
		PlayerCache.AddPlayerControl(blocked.Object);
		PlayerCache.AddPlayerControl(swappable.Object);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		EntangleSystem system = EntangleSystem.Get();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		group.Tick(20.0f);
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);
		this.context.ResetRpcBuffers();

		// Act
		bool executed = handler.ExecuteSwap(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.True(executed);
		Assert.Equal((byte)3, this.context.LastSentSystemBytes[3]);
		selfNet.Verify(t => t.SnapTo(new Vector2(9f, 8f)), Times.Once);
		swappableNet.Verify(t => t.SnapTo(new Vector2(1f, 1f)), Times.Once);
	}

	[Fact]
	public void ExecuteSwap_WhenCooldownNotFinished_ReturnsFalseWithoutConsumingOrSendingRpc()
	{
		// Arrange
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		PlayerCache.AddPlayerControl(partner.Object);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		EntangleSystem system = new EntangleSystem();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);
		this.context.ResetRpcBuffers();

		// Act
		bool executed = handler.ExecuteSwap(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.False(executed);
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.Equal(3, group.RemainingCount);
		Assert.Equal(20.0f, group.CoolDownTimer);
	}

	[Fact]
	public void ExecuteSwap_WhenNoSwappablePartner_ReturnsFalseWithoutConsuming()
	{
		// Arrange
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		partner.SetupGet(p => p.inMovingPlat).Returns(true);
		PlayerCache.AddPlayerControl(partner.Object);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		EntangleSystem system = new EntangleSystem();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		group.Tick(20.0f);
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);
		this.context.ResetRpcBuffers();

		// Act
		bool executed = handler.ExecuteSwap(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.False(executed);
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.Equal(3, group.RemainingCount);
		Assert.True(status.HasAlivePartner);
		Assert.False(status.HasSwappablePartner);
	}

	[Fact]
	public void ExecuteSwap_WhenSelfInVent_ReturnsFalseWithoutRpc()
	{
		// Arrange
		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(true);
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(5f, 5f, 0f), false, false);
		PlayerCache.AddPlayerControl(partner.Object);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		EntangleSystem system = new EntangleSystem();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		group.Tick(20.0f);
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);
		this.context.ResetRpcBuffers();

		// Act
		bool executed = handler.ExecuteSwap(this.context.LocalPlayerMock.Object, 10);

		// Assert
		Assert.False(executed);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void SyncButtonTimer_WhenButtonNull_DoesNotCreateGroup()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);

		// Act
		handler.SyncButtonTimer(null, 10, 0.016f);
		bool found = system.TryGetGroup(10, out _);

		// Assert
		Assert.False(found);
	}

	[Fact]
	public void SyncButtonTimer_WhenButtonNotNull_AppliesSharedCooldownTimer()
	{
		// Arrange
		EntangleRole role = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.TestButton);
		role.CreateAbility();
		EntangleSystem system = EntangleSystem.Get();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		group.Tick(8.0f);
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);

		// Act
		handler.SyncButtonTimer(role.Button, 10, 0.016f);

		// Assert
		Assert.Equal(12.0f, role.Button!.Timer);
	}

	[Fact]
	public void SyncButtonTimer_WhenExternalTimerShortened_PropagatesSharedCoolDown()
	{
		// Arrange
		EntangleRole role = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[1] = role;
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.TestButton);
		role.CreateAbility();
		EntangleSystem system = EntangleSystem.Get();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		group.Tick(5.0f);
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);
		handler.SyncButtonTimer(role.Button, 10, 0.016f);
		this.context.ResetRpcBuffers();
		role.Button!.SetCooldownTimer(0.1f);

		// Act
		handler.SyncButtonTimer(role.Button, 10, 0.016f);

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)EntangleSystem.Ops.SyncSharedCoolDown, this.context.LastSentSystemBytes[1]);
		Assert.Equal(0.1f, group.CoolDownTimer);
		Assert.Equal(0.1f, role.Button.Timer);
	}

	[Fact]
	public void SyncButtonTimer_WhenStateVersionChanged_OverwritesButtonWithoutRpc()
	{
		// Arrange
		EntangleRole role = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[1] = role;
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.TestButton);
		role.CreateAbility();
		EntangleSystem system = EntangleSystem.Get();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		group.Tick(15.0f);
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);
		handler.SyncButtonTimer(role.Button, 10, 0.016f);
		this.context.ResetRpcBuffers();
		group.ResetCoolDown();

		// Act
		handler.SyncButtonTimer(role.Button, 10, 0.016f);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.Equal(20.0f, role.Button!.Timer);
	}

	[Fact]
	public void RefreshPartnerStatus_WhenLocalPlayerNull_ClearsFlags()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		EntangleStatusModel status = new EntangleStatusModel(3, 20.0f);
		status.UpdatePartnerStatus(true, true);
		EntangleAbilityHandler handler = new EntangleAbilityHandler(status, system);

		// Act
		handler.RefreshPartnerStatus(null, 10);

		// Assert
		Assert.False(status.HasAlivePartner);
		Assert.False(status.HasSwappablePartner);
		Assert.True(status.IsDeadAbility);
	}
}
