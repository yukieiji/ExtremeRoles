using System;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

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
public sealed class EntangleSystemTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;

	public EntangleSystemTests()
	{
		this.context = new RoleTestContext();
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		try
		{
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			setMinigame(null);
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
	public void EnsureGroup_ClampsNegativeInitialValues()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();

		// Act
		EntangleSystem.GroupState created = system.EnsureGroup(1, -2, -5.0f);

		// Assert
		Assert.Equal(0, created.RemainingCount);
		Assert.Equal(0.0f, created.MaxCoolTime);
		Assert.Equal(0.0f, created.CoolDownTimer);
	}

	[Fact]
	public void EnsureGroup_WhenExistingHadZeroMaxCoolTime_SyncsMaxCoolTimeAndTimer()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		EntangleSystem.GroupState existing = system.EnsureGroup(1, 3, 0.0f);

		// Act
		EntangleSystem.GroupState synced = system.EnsureGroup(1, 9, 20.0f);

		// Assert
		Assert.Same(existing, synced);
		Assert.Equal(3, synced.RemainingCount);
		Assert.Equal(20.0f, synced.MaxCoolTime);
		Assert.Equal(20.0f, synced.CoolDownTimer);
		Assert.Equal(1, synced.StateVersion);
	}

	[Fact]
	public void EnsureGroup_WhenAlreadyConfigured_KeepsExistingValues()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		EntangleSystem.GroupState existing = system.EnsureGroup(1, 3, 20.0f);

		// Act
		EntangleSystem.GroupState kept = system.EnsureGroup(1, 5, 40.0f);

		// Assert
		Assert.Same(existing, kept);
		Assert.Equal(3, kept.RemainingCount);
		Assert.Equal(20.0f, kept.MaxCoolTime);
		Assert.Equal(20.0f, kept.CoolDownTimer);
	}

	[Fact]
	public void Deteriorate_WhenNotTaskPhase_DoesNotTickTimer()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 25.0f);
		setupPairPlayers(10, false, false, 3, 25.0f);
		this.context.SetProgressState(GameProgressSystem.Progress.Meeting);

		// Act
		system.Deteriorate(5.0f);

		// Assert
		Assert.Equal(25.0f, group.CoolDownTimer);
	}

	[Fact]
	public void Deteriorate_WhenAbilityButtonLocked_StopsCooldown()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		setupPairPlayers(10, false, false, 3, 20.0f);
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		ButtonLockSystem lockSystem = ButtonLockSystem.CreateOrGetAbilityButtonLockSystem();
		lockSystem.Lock((int)ButtonLockSystem.ConditionId.Boxer);

		// Act
		system.Deteriorate(6.0f);

		// Assert
		Assert.Equal(20.0f, group.CoolDownTimer);
	}

	[Fact]
	public void Deteriorate_AfterAbilityButtonUnlocked_ResumesCooldown()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		setupPairPlayers(10, false, false, 3, 20.0f);
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		ButtonLockSystem lockSystem = ButtonLockSystem.CreateOrGetAbilityButtonLockSystem();
		lockSystem.Lock((int)ButtonLockSystem.ConditionId.Boxer);
		system.Deteriorate(6.0f);
		lockSystem.UnLock((int)ButtonLockSystem.ConditionId.Boxer);

		// Act
		system.Deteriorate(4.0f);

		// Assert
		Assert.Equal(16.0f, group.CoolDownTimer);
	}

	[Fact]
	public void Deteriorate_WhenTwoAliveMembers_TicksCooldown()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		setupPairPlayers(10, false, false, 3, 20.0f);
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);

		// Act
		system.Deteriorate(7.0f);

		// Assert
		Assert.Equal(13.0f, group.CoolDownTimer);
	}

	[Fact]
	public void Deteriorate_WhenMultiAssignedEntangleAlive_CountsBothMembers()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(2f, 2f, 0f), false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(5f, 5f, 0f), false, false);
		Buddy multi1 = new Buddy();
		multi1.CanHasAnotherRole = true;
		multi1.SetAnotherRole(EntangleTestHelper.CreateInitializedRole(this.context, 30, 3, 20.0f));
		EntangleRole r2 = EntangleTestHelper.CreateInitializedRole(this.context, 30, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = multi1;
		ExtremeRoleManager.GameRole[3] = r2;
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(30, 3, 20.0f);

		// Act
		system.Deteriorate(5.0f);

		// Assert
		Assert.Equal(15.0f, group.CoolDownTimer);
	}

	[Fact]
	public void Deteriorate_WhenPartnerDead_StopsCooldown()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(2f, 2f, 0f), false, false);
		var (p2, info2) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(5f, 5f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		system.Deteriorate(7.0f);
		info2.SetupGet(d => d.IsDead).Returns(true);

		// Act
		system.Deteriorate(5.0f);

		// Assert
		Assert.Equal(13.0f, group.CoolDownTimer);
	}

	[Fact]
	public void Deteriorate_WhenPartnerRevived_ResumesFromFrozenCooldown()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(2f, 2f, 0f), false, false);
		var (p2, info2) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(5f, 5f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 10, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(10, 3, 20.0f);
		system.Deteriorate(7.0f);
		info2.SetupGet(d => d.IsDead).Returns(true);
		system.Deteriorate(5.0f);
		info2.SetupGet(d => d.IsDead).Returns(false);

		// Act
		system.Deteriorate(4.0f);

		// Assert
		Assert.Equal(9.0f, group.CoolDownTimer);
	}

	[Fact]
	public void Deteriorate_KeepsGroupsIsolatedAndSkipsZeroRemainingOrNegativeDelta()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A1", new Vector3(1f, 1f, 0f), false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "A2", new Vector3(2f, 2f, 0f), false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(4, "B1", new Vector3(3f, 3f, 0f), false, false);
		var (p4, _) = RoleTestContext.CreatePlayerMock(5, "B2", new Vector3(4f, 4f, 0f), true, false);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 1, 3, 15.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 1, 3, 15.0f);
		ExtremeRoleManager.GameRole[4] = EntangleTestHelper.CreateInitializedRole(this.context, 2, 3, 15.0f);
		ExtremeRoleManager.GameRole[5] = EntangleTestHelper.CreateInitializedRole(this.context, 2, 3, 15.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		PlayerCache.AddPlayerControl(p3.Object);
		PlayerCache.AddPlayerControl(p4.Object);
		EntangleSystem.GroupState g1 = system.EnsureGroup(1, 2, 15.0f);
		EntangleSystem.GroupState g2 = system.EnsureGroup(2, 2, 15.0f);
		EntangleSystem.GroupState g3 = system.EnsureGroup(3, 0, 15.0f);
		system.Deteriorate(-1.0f);

		// Act
		system.Deteriorate(6.0f);

		// Assert
		Assert.Equal(9.0f, g1.CoolDownTimer);
		Assert.Equal(15.0f, g2.CoolDownTimer);
		Assert.Equal(15.0f, g3.CoolDownTimer);
	}

	[Fact]
	public void UpdateSystem_WhenHostReceivesValidRequestSwap_CommitsSwapAndSnapsBothWithTruePositions()
	{
		// Arrange
		EntangleSystem system = EntangleSystem.Get();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1.0f, 2.0f, 0f), false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(7.0f, 8.0f, 0f), false, false);
		p1.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.2f, 2.4f));
		p2.Setup(p => p.GetTruePosition()).Returns(new Vector2(7.2f, 8.4f));
		Mock<CustomNetworkTransform> net1 = new(IntPtr.Zero);
		Mock<CustomNetworkTransform> net2 = new(IntPtr.Zero);
		p1.SetupGet(p => p.NetTransform).Returns(net1.Object);
		p2.SetupGet(p => p.NetTransform).Returns(net2.Object);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(5, 3, 20.0f);
		group.Tick(20.0f);
		MessageReader reader = createRequestSwapReader(5, 2, 3);

		// Act
		system.UpdateSystem(p1.Object, reader);

		// Assert
		net1.Verify(t => t.SnapTo(new Vector2(7.2f, 8.4f)), Times.Once);
		net2.Verify(t => t.SnapTo(new Vector2(1.2f, 2.4f)), Times.Once);
		Assert.Equal(2, group.RemainingCount);
		Assert.Equal(20.0f, group.CoolDownTimer);
	}

	[Fact]
	public void UpdateSystem_WhenHostReceivesConcurrentRequestSwaps_RejectsSecondSwap()
	{
		// Arrange
		EntangleSystem system = EntangleSystem.Get();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1.0f, 2.0f, 0f), false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(7.0f, 8.0f, 0f), false, false);
		Mock<CustomNetworkTransform> net1 = new(IntPtr.Zero);
		Mock<CustomNetworkTransform> net2 = new(IntPtr.Zero);
		p1.SetupGet(p => p.NetTransform).Returns(net1.Object);
		p2.SetupGet(p => p.NetTransform).Returns(net2.Object);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(5, 3, 20.0f);
		group.Tick(20.0f);
		MessageReader first = createRequestSwapReader(5, 2, 3);
		MessageReader second = createRequestSwapReader(5, 3, 2);
		system.UpdateSystem(p1.Object, first);

		// Act
		system.UpdateSystem(p2.Object, second);

		// Assert
		net1.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Once);
		net2.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Once);
		Assert.Equal(2, group.RemainingCount);
		Assert.Equal(20.0f, group.CoolDownTimer);
	}

	[Fact]
	public void UpdateSystem_WhenNonHostReceivesRequestSwap_IgnoresRequest()
	{
		// Arrange
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		EntangleSystem system = EntangleSystem.Get();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1f, 2f, 0f), false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(5f, 6f, 0f), false, false);
		Mock<CustomNetworkTransform> net1 = new(IntPtr.Zero);
		Mock<CustomNetworkTransform> net2 = new(IntPtr.Zero);
		p1.SetupGet(p => p.NetTransform).Returns(net1.Object);
		p2.SetupGet(p => p.NetTransform).Returns(net2.Object);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(5, 3, 20.0f);
		group.Tick(20.0f);
		MessageReader reader = createRequestSwapReader(5, 2, 3);

		// Act
		system.UpdateSystem(p1.Object, reader);

		// Assert
		net1.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Never);
		net2.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Never);
		Assert.Equal(3, group.RemainingCount);
	}

	[Fact]
	public void ApplyCommitSwap_WhenLocalPlayerIsTargetWithOpenMinigame_ForceClosesMinigame()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		Mock<CustomNetworkTransform> selfNet = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(selfNet.Object);
		var (partner, _) = RoleTestContext.CreatePlayerMock(2, "Partner", new Vector3(6f, 7f, 0f), false, false);
		Mock<CustomNetworkTransform> partnerNet = new(IntPtr.Zero);
		partner.SetupGet(p => p.NetTransform).Returns(partnerNet.Object);
		ExtremeRoleManager.GameRole[1] = EntangleTestHelper.CreateInitializedRole(this.context, 9, 3, 20.0f);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 9, 3, 20.0f);
		PlayerCache.AddPlayerControl(partner.Object);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		setMinigame(minigame.Object);

		// Act
		system.ApplyCommitSwap(9, 2, 1, new Vector2(6f, 7f), new Vector2(0f, 0f), 2);

		// Assert
		minigame.Verify(m => m.ForceClose(), Times.Once);
		selfNet.Verify(t => t.SnapTo(new Vector2(6f, 7f)), Times.Once);
		partnerNet.Verify(t => t.SnapTo(new Vector2(0f, 0f)), Times.Once);
	}

	[Fact]
	public void ApplyCommitSwap_WhenLocalPlayerIsThirdParty_DoesNotCloseMinigame()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1f, 2f, 0f), false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(6f, 7f, 0f), false, false);
		Mock<CustomNetworkTransform> net1 = new(IntPtr.Zero);
		Mock<CustomNetworkTransform> net2 = new(IntPtr.Zero);
		p1.SetupGet(p => p.NetTransform).Returns(net1.Object);
		p2.SetupGet(p => p.NetTransform).Returns(net2.Object);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 9, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 9, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		setMinigame(minigame.Object);

		// Act
		system.ApplyCommitSwap(9, 2, 3, new Vector2(1f, 2f), new Vector2(6f, 7f), 2);

		// Assert
		minigame.Verify(m => m.ForceClose(), Times.Never);
		net1.Verify(t => t.SnapTo(new Vector2(6f, 7f)), Times.Once);
		net2.Verify(t => t.SnapTo(new Vector2(1f, 2f)), Times.Once);
	}

	[Theory]
	[InlineData(true, false, false, false, 5, 5, true)]
	[InlineData(false, true, false, false, 5, 5, true)]
	[InlineData(false, false, true, false, 5, 5, true)]
	[InlineData(false, false, false, true, 5, 5, true)]
	[InlineData(false, false, false, false, 5, 6, true)]
	[InlineData(false, false, false, false, 5, 5, false)]
	public void ApplyCommitSwap_WhenInvalidStateOrGroup_RejectsWithoutSnapping(
		bool targetDead,
		bool targetInVent,
		bool targetOnLadder,
		bool targetInMovingPlat,
		int groupId,
		int targetGroupId,
		bool isTaskPhase)
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1f, 2f, 0f), false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(6f, 7f, 0f), targetDead, false);
		p2.SetupGet(p => p.inVent).Returns(targetInVent);
		p2.SetupGet(p => p.onLadder).Returns(targetOnLadder);
		p2.SetupGet(p => p.inMovingPlat).Returns(targetInMovingPlat);
		Mock<CustomNetworkTransform> net1 = new(IntPtr.Zero);
		Mock<CustomNetworkTransform> net2 = new(IntPtr.Zero);
		p1.SetupGet(p => p.NetTransform).Returns(net1.Object);
		p2.SetupGet(p => p.NetTransform).Returns(net2.Object);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, groupId, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, targetGroupId, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(groupId, 3, 20.0f);
		group.Tick(20.0f);
		this.context.SetProgressState(
			isTaskPhase ? GameProgressSystem.Progress.Task : GameProgressSystem.Progress.Meeting);

		// Act
		system.ApplyCommitSwap(groupId, 2, 3, new Vector2(1f, 2f), new Vector2(6f, 7f), 2);

		// Assert
		net1.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Never);
		net2.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Never);
		Assert.Equal(3, group.RemainingCount);
	}

	[Fact]
	public void ApplyCommitSwap_WhenSamePlayerId_RejectsWithoutSnapping()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1f, 2f, 0f), false, false);
		Mock<CustomNetworkTransform> net1 = new(IntPtr.Zero);
		p1.SetupGet(p => p.NetTransform).Returns(net1.Object);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(5, 3, 20.0f);
		group.Tick(20.0f);

		// Act
		system.ApplyCommitSwap(5, 2, 2, new Vector2(1f, 2f), new Vector2(1f, 2f), 2);

		// Assert
		net1.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Never);
		Assert.Equal(3, group.RemainingCount);
	}

	[Fact]
	public void UpdateSystem_WhenSyncSharedCountFromMember_UpdatesGroupCount()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1f, 2f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 7, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(7, 3, 20.0f);
		MessageReader reader = createSyncCountReader(7, 5);

		// Act
		system.UpdateSystem(p1.Object, reader);

		// Assert
		Assert.Equal(5, group.RemainingCount);
	}

	[Fact]
	public void UpdateSystem_WhenSyncSharedCountFromNonMember_IgnoresMessage()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (stranger, _) = RoleTestContext.CreatePlayerMock(4, "Stranger", new Vector3(1f, 2f, 0f), false, false);
		ExtremeRoleManager.GameRole[4] = new SpecialCrew();
		PlayerCache.AddPlayerControl(stranger.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(7, 3, 20.0f);
		MessageReader reader = createSyncCountReader(7, 9);

		// Act
		system.UpdateSystem(stranger.Object, reader);

		// Assert
		Assert.Equal(3, group.RemainingCount);
	}

	[Fact]
	public void UpdateSystem_WhenSyncSharedCoolDownFromMember_ClampsAndUpdatesTimer()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1f, 2f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 7, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(7, 3, 20.0f);
		MessageReader reader = createSyncCoolDownReader(7, 0.1f);

		// Act
		system.UpdateSystem(p1.Object, reader);

		// Assert
		Assert.Equal(0.1f, group.CoolDownTimer);
		Assert.Equal(1, group.StateVersion);
	}

	[Fact]
	public void UpdateSystem_WhenSyncSharedCoolDownExceedsMax_ClampsToMaxCoolTime()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1f, 2f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 7, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(7, 3, 20.0f);
		MessageReader reader = createSyncCoolDownReader(7, 99.0f);

		// Act
		system.UpdateSystem(p1.Object, reader);

		// Assert
		Assert.Equal(20.0f, group.CoolDownTimer);
	}

	[Fact]
	public void UpdateSystem_WhenUnknownOps_IgnoresMessageWithoutFurtherReads()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		EntangleSystem.GroupState group = system.EnsureGroup(1, 3, 20.0f);
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.Setup(r => r.ReadByte()).Returns((byte)99);

		// Act
		system.UpdateSystem(this.context.LocalPlayerMock.Object, readerMock.Object);

		// Assert
		Assert.Equal(3, group.RemainingCount);
		Assert.Equal(20.0f, group.CoolDownTimer);
		readerMock.Verify(r => r.ReadByte(), Times.Once);
		readerMock.Verify(r => r.ReadPackedInt32(), Times.Never);
		readerMock.Verify(r => r.ReadSingle(), Times.Never);
	}

	[Fact]
	public void UpdateSystem_WhenCommitSwapOps_AppliesSwapAndUpdatesGroup()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(1.0f, 2.0f, 0f), false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(7.0f, 8.0f, 0f), false, false);
		Mock<CustomNetworkTransform> net1 = new(IntPtr.Zero);
		Mock<CustomNetworkTransform> net2 = new(IntPtr.Zero);
		p1.SetupGet(p => p.NetTransform).Returns(net1.Object);
		p2.SetupGet(p => p.NetTransform).Returns(net2.Object);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, 5, 3, 20.0f);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		EntangleSystem.GroupState group = system.EnsureGroup(5, 3, 20.0f);
		group.Tick(20.0f);
		MessageReader reader = createCommitSwapReader(5, 2, 3, 1.0f, 2.0f, 7.0f, 8.0f, 2);

		// Act
		system.UpdateSystem(p1.Object, reader);

		// Assert
		net1.Verify(t => t.SnapTo(new Vector2(7.0f, 8.0f)), Times.Once);
		net2.Verify(t => t.SnapTo(new Vector2(1.0f, 2.0f)), Times.Once);
		Assert.Equal(2, group.RemainingCount);
		Assert.Equal(20.0f, group.CoolDownTimer);
	}

	[Theory]
	[InlineData(ResetTiming.MeetingStart, 20.0f)]
	[InlineData(ResetTiming.ExiledEnd, 5.0f)]
	[InlineData(ResetTiming.MeetingEnd, 5.0f)]
	[InlineData(ResetTiming.OnPlayer, 5.0f)]
	public void Reset_ResetsCooldownOnlyOnMeetingStartAndKeepsCount(
		ResetTiming timing,
		float expectedCooldown)
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();
		EntangleSystem.GroupState group = system.EnsureGroup(1, 3, 20.0f);
		group.CommitSwap(2);
		group.Tick(15.0f);

		// Act
		system.Reset(timing, null);

		// Assert
		Assert.Equal(expectedCooldown, group.CoolDownTimer);
		Assert.Equal(2, group.RemainingCount);
	}

	[Fact]
	public void TryGetGroup_WhenMissing_ReturnsFalse()
	{
		// Arrange
		EntangleSystem system = new EntangleSystem();

		// Act
		bool found = system.TryGetGroup(999, out EntangleSystem.GroupState? state);

		// Assert
		Assert.False(found);
		Assert.Null(state);
	}

	private void setupPairPlayers(int controlId, bool p1Dead, bool p2Dead, int count, float coolTime)
	{
		var (p1, _) = RoleTestContext.CreatePlayerMock(2, "A", new Vector3(2f, 2f, 0f), p1Dead, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(3, "B", new Vector3(5f, 5f, 0f), p2Dead, false);
		ExtremeRoleManager.GameRole[2] = EntangleTestHelper.CreateInitializedRole(this.context, controlId, count, coolTime);
		ExtremeRoleManager.GameRole[3] = EntangleTestHelper.CreateInitializedRole(this.context, controlId, count, coolTime);
		PlayerCache.AddPlayerControl(p1.Object);
		PlayerCache.AddPlayerControl(p2.Object);
	}

	private static void setMinigame(Minigame? minigame)
	{
		Mock<MockMinigameget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(minigame!);
		MockMinigameget_InstanceHelper.Instance = helper.Object;
	}

	private static MessageReader createRequestSwapReader(
		int gameControlId,
		byte callerPlayerId,
		byte targetPlayerId)
	{
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)EntangleSystem.Ops.RequestSwap)
			.Returns(callerPlayerId)
			.Returns(targetPlayerId);
		readerMock.Setup(r => r.ReadPackedInt32()).Returns(gameControlId);
		return readerMock.Object;
	}

	private static MessageReader createCommitSwapReader(
		int gameControlId,
		byte callerPlayerId,
		byte targetPlayerId,
		float callerX,
		float callerY,
		float targetX,
		float targetY,
		int nextRemainingCount)
	{
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)EntangleSystem.Ops.CommitSwap)
			.Returns(callerPlayerId)
			.Returns(targetPlayerId);
		readerMock.SetupSequence(r => r.ReadPackedInt32())
			.Returns(gameControlId)
			.Returns(nextRemainingCount);
		readerMock.SetupSequence(r => r.ReadSingle())
			.Returns(callerX)
			.Returns(callerY)
			.Returns(targetX)
			.Returns(targetY);
		return readerMock.Object;
	}

	private static MessageReader createSyncCountReader(int gameControlId, int newCount)
	{
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.Setup(r => r.ReadByte()).Returns((byte)EntangleSystem.Ops.SyncSharedCount);
		readerMock.SetupSequence(r => r.ReadPackedInt32())
			.Returns(gameControlId)
			.Returns(newCount);
		return readerMock.Object;
	}

	private static MessageReader createSyncCoolDownReader(int gameControlId, float newCoolTime)
	{
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.Setup(r => r.ReadByte()).Returns((byte)EntangleSystem.Ops.SyncSharedCoolDown);
		readerMock.Setup(r => r.ReadPackedInt32()).Returns(gameControlId);
		readerMock.Setup(r => r.ReadSingle()).Returns(newCoolTime);
		return readerMock.Object;
	}
}
