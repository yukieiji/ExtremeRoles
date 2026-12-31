using System;
using System.Collections.Generic;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Combination.Broker;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Broker;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BrokerRoleTests : IDisposable
{
	private static readonly FieldInfo visualField = typeof(BrokerRole)
		.GetField("visual", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo playerIconsField = typeof(BrokerVisual)
		.GetField("playerIcons", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo buttonStateField = typeof(ExtremeAbilityButton)
		.GetField("<State>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;

	public BrokerRoleTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetupArrowTemplate();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Broker);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			this.context.ClientMock.SetupGet(c => c.AmHost).Returns(true);
			setMinigame(null);

			Mock<ShipStatus> shipMock = new(IntPtr.Zero);
			this.context.SetShipStatus(shipMock.Object);

			Mock<MockPhysicsHelpersAnyNonTriggersBetweenHelper> physicsMock = new();
			physicsMock
				.Setup(p => p.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
				.Returns(false);
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = physicsMock.Object;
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

	private static void setMinigame(Minigame? minigame)
	{
		Mock<MockMinigameget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(minigame!);
		MockMinigameget_InstanceHelper.Instance = helper.Object;
	}

	private static BrokerRole createInitializedBroker(int controlId)
	{
		BrokerManager manager = new();
		manager.CreateRoleAllOption();
		BrokerRole role = (BrokerRole)manager.BaseRole.Clone();
		role.Initialize();
		role.SetControlId(controlId);
		return role;
	}

	private static (Mock<PoolablePlayer> pool, Mock<AspectPosition> aspect, List<bool> activeCalls)
		attachPoolIcon(BrokerRole role, byte playerId)
	{
		List<bool> activeCalls = [];
		Mock<AspectPosition> aspect = new(IntPtr.Zero);
		aspect.SetupProperty(a => a.Alignment);
		aspect.SetupProperty(a => a.anchorPoint);
		aspect.SetupProperty(a => a.DistanceFromEdge);
		aspect.Setup(a => a.AdjustPosition());

		Mock<GameObject> poolGo = new(IntPtr.Zero);
		poolGo.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool v) => activeCalls.Add(v));
		poolGo.Setup(g => g.AddComponent<AspectPosition>()).Returns(aspect.Object);

		Mock<PoolablePlayer> pool = new(IntPtr.Zero);
		pool.SetupGet(p => p.gameObject).Returns(poolGo.Object);

		BrokerVisual visual = (BrokerVisual)visualField.GetValue(role)!;
		playerIconsField.SetValue(visual, new Dictionary<byte, PoolablePlayer>
		{
			[playerId] = pool.Object,
		});
		return (pool, aspect, activeCalls);
	}

	[Fact]
	public void RoleSpecificInit_LoadsAllOptionsAndWiresStatusAbilityVisual()
	{
		// Arrange
		BrokerManager manager = new();
		manager.CreateRoleAllOption();
		this.context.SetOptionSelection(manager.Loader, BrokerRole.Option.WantedRange, 2);
		this.context.SetOptionSelection(manager.Loader, BrokerRole.Option.IsExcludeFakeImpostor, 0);
		this.context.SetOptionSelection(manager.Loader, BrokerRole.Option.KillCoolReduceTime, 4);
		this.context.SetOptionSelection(manager.Loader, BrokerRole.Option.AbilityCoolReduceTime, 6);
		this.context.SetOptionSelection(manager.Loader, BrokerRole.Option.AddAbilityCount, 3);
		this.context.SetOptionSelection(manager.Loader, BrokerRole.Option.IsShowArrow, 1);
		this.context.SetOptionSelection(manager.Loader, BrokerRole.Option.ArrowUpdateCycle, 4);

		BrokerRole role = (BrokerRole)manager.BaseRole.Clone();

		// Act
		role.Initialize();
		role.SetControlId(7);
		BrokerStatusModel? status = role.Status as BrokerStatusModel;

		// Assert
		Assert.NotNull(status);
		Assert.NotNull(role.Visual);
		Assert.NotNull(role.AbilityClass);
		Assert.Equal(1.0f, status.Config.WantedRange, precision: 4);
		Assert.False(status.Config.IsExcludeFakeImpostor);
		Assert.Equal(2.0f, status.Config.KillCoolReduceTime, precision: 4);
		Assert.Equal(3.0f, status.Config.AbilityCoolReduceTime, precision: 4);
		Assert.Equal(3, status.Config.AddAbilityCount);
		Assert.True(status.Config.IsShowArrow);
		Assert.Equal(3.0f, status.Config.ArrowUpdateCycle, precision: 4);
	}

	[Fact]
	public void IsSameTeam_ForSameGroupBroker_ReturnsTrue()
	{
		// Arrange
		BrokerRole self = createInitializedBroker(1);
		BrokerRole partner = createInitializedBroker(1);

		// Act
		bool result = self.IsSameTeam(partner);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsSameTeam_ForOtherGroupBroker_ReturnsTrueBecauseBothImpostor()
	{
		// Arrange
		BrokerRole self = createInitializedBroker(1);
		BrokerRole otherGroup = createInitializedBroker(2);

		// Act
		bool result = self.IsSameTeam(otherGroup);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsSameTeam_ForCrewmate_ReturnsFalse()
	{
		// Arrange
		BrokerRole self = createInitializedBroker(1);
		SpecialCrew crew = new();

		// Act
		bool result = self.IsSameTeam(crew);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void GetRolePlayerNameTag_ForPartnerBroker_ReturnsEmpty()
	{
		// Arrange
		BrokerRole self = createInitializedBroker(1);
		BrokerRole partner = createInitializedBroker(1);

		// Act
		string tag = self.GetRolePlayerNameTag(partner, 2);

		// Assert
		Assert.Equal(string.Empty, tag);
	}

	[Fact]
	public void GetRolePlayerNameTag_ForWantedTargetWithLoverAnotherRole_CombinesTags()
	{
		// Arrange
		BrokerRole self = createInitializedBroker(1);
		Lover anotherLover = new();
		anotherLover.SetControlId(10);
		self.CanHasAnotherRole = true;
		self.SetAnotherRole(anotherLover);

		Lover targetLover = new();
		targetLover.SetControlId(10);
		BrokerSystem.GetOrRegister().SetTarget(1, 6, 1);

		// Act
		string tag = self.GetRolePlayerNameTag(targetLover, 6);

		// Assert
		Assert.Contains("♥", tag);
		Assert.Contains(BrokerVisual.TargetTag, tag);
	}

	[Fact]
	public void GetRolePlayerNameTag_WhenVisualIsNull_ReturnsBaseTag()
	{
		// Arrange
		BrokerRole self = new();

		// Act
		string tag = self.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.Equal(string.Empty, tag);
	}

	[Fact]
	public void GetFullDescription_WithoutTarget_ShowsNoTargetAndNoPartnerList()
	{
		// Arrange
		BrokerRole self = createInitializedBroker(1);

		// Act
		string desc = self.GetFullDescription();

		// Assert
		Assert.Contains("BrokerNoTarget", desc);
		Assert.DoesNotContain("BrokerCurrentPartners", desc);
	}

	[Fact]
	public void GetFullDescription_WithAliveTarget_ShowsTargetName()
	{
		// Arrange
		BrokerRole self = createInitializedBroker(1);
		var (p4, _) = RoleTestContext.CreatePlayerMock(4, "WantedCrew", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p4.Object);
		BrokerSystem.GetOrRegister().SetTarget(1, 4, 2);

		// Act
		string desc = self.GetFullDescription();

		// Assert
		Assert.Contains("WantedCrew", desc);
		Assert.DoesNotContain("BrokerNoTarget", desc);
	}

	[Fact]
	public void GetFullDescription_WithDeadTarget_ShowsNoTarget()
	{
		// Arrange
		BrokerRole self = createInitializedBroker(1);
		var (p4, _) = RoleTestContext.CreatePlayerMock(4, "DeadCrew", Vector3.zero, true, false);
		PlayerCache.AddPlayerControl(p4.Object);
		BrokerSystem.GetOrRegister().SetTarget(1, 4, 2);

		// Act
		string desc = self.GetFullDescription();

		// Assert
		Assert.Contains("BrokerNoTarget", desc);
		Assert.DoesNotContain("DeadCrew", desc);
	}

	[Fact]
	public void GetFullDescription_WhenStatusIsNull_ShowsNoTarget()
	{
		// Arrange
		BrokerRole self = new();

		// Act
		string desc = self.GetFullDescription();

		// Assert
		Assert.Contains("BrokerNoTarget", desc);
	}

	[Fact]
	public void CreateAbility_BuildsCountBasedButton()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(3);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.IsType<CountBehavior>(role.Button.Behavior);
	}

	[Fact]
	public void IsAbilityUse_WhenAbilityNotInitialized_ReturnsFalse()
	{
		// Arrange
		BrokerRole role = new();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetInRange_ReturnsTrue()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(3);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		var (target, targetInfo) = RoleTestContext.CreatePlayerMock(2, "TargetCrew", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, targetInfo.Object);
		PlayerCache.AddPlayerControl(target.Object);
		role.CreateAbility();
		buttonStateField.SetValue(role.Button, AbilityState.Ready);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_AfterTargetFound_SendsHostWantedRpc()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(3);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		var (target, targetInfo) = RoleTestContext.CreatePlayerMock(2, "TargetCrew", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, targetInfo.Object);
		PlayerCache.AddPlayerControl(target.Object);
		role.IsAbilityUse();

		// Act
		bool used = role.UseAbility();
		byte[] bytes = [.. this.context.LastSentSystemBytes];
		int[] packed = [.. this.context.LastSentSystemPackedInts];

		// Assert
		Assert.True(used);
		Assert.Equal([(byte)ExtremeSystemType.BrokerSystem, (byte)BrokerSystem.Ops.SetTarget, (byte)2], bytes);
		Assert.Equal([3], packed);
	}

	[Fact]
	public void UseAbility_WithoutPriorTargetSearch_ReturnsFalse()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(3);

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
	}

	[Fact]
	public void Update_WhenMinigameOpen_HidesDisplay()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(1);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		BrokerSystem.GetOrRegister().SetTarget(1, 2, 1);
		var (_, _, activeCalls) = attachPoolIcon(role, 2);
		role.Update(this.context.LocalPlayerMock.Object);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		setMinigame(minigame.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal([true, false], activeCalls);
	}

	[Fact]
	public void Update_WhenNotTaskPhase_HidesDisplay()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(1);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		BrokerSystem.GetOrRegister().SetTarget(1, 2, 1);
		var (_, _, activeCalls) = attachPoolIcon(role, 2);
		role.Update(this.context.LocalPlayerMock.Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Meeting);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal([true, false], activeCalls);
	}

	[Fact]
	public void Update_WhenRolePlayerDead_HidesDisplay()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(1);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		BrokerSystem.GetOrRegister().SetTarget(1, 2, 1);
		var (_, _, activeCalls) = attachPoolIcon(role, 2);
		role.Update(this.context.LocalPlayerMock.Object);
		var (deadLocal, _) = RoleTestContext.CreatePlayerMock(1, "Local", Vector3.zero, true, false);

		// Act
		role.Update(deadLocal.Object);

		// Assert
		Assert.Equal([true, false], activeCalls);
	}

	[Fact]
	public void Update_WhenCombinedWithBountyHunter_OffsetsTargetIcon()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(1);
		role.CanHasAnotherRole = true;
		role.SetAnotherRole(new BountyHunter());
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		BrokerSystem.GetOrRegister().SetTarget(1, 2, 1);
		var (_, aspect, _) = attachPoolIcon(role, 2);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(1.15f, aspect.Object.DistanceFromEdge.x, precision: 4);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenLocalPlayerKilled_HidesDisplayAndClearsPendingTarget()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(1);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		var (target, targetInfo) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, targetInfo.Object);
		PlayerCache.AddPlayerControl(target.Object);
		BrokerSystem.GetOrRegister().SetTarget(1, 3, 1);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "T3", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p3.Object);
		var (_, _, activeCalls) = attachPoolIcon(role, 3);
		role.Update(this.context.LocalPlayerMock.Object);
		role.IsAbilityUse();

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, target.Object);
		bool usedAfter = role.UseAbility();

		// Assert
		Assert.Equal([true, false], activeCalls);
		Assert.False(usedAfter);
	}

	[Fact]
	public void ExiledAction_WhenLocalPlayerExiled_HidesDisplay()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(1);
		BrokerSystem.GetOrRegister().SetTarget(1, 3, 1);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "T3", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p3.Object);
		var (_, _, activeCalls) = attachPoolIcon(role, 3);
		role.Update(this.context.LocalPlayerMock.Object);

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal([true, false], activeCalls);
	}

	[Fact]
	public void HookMurderPlayer_WhenPartnerKillsTarget_AppliesBonusAndClearsTarget()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(1);
		ExtremeRoleManager.GameRole[1] = role;
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(1, 2, 2);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
		PlayerCache.AddPlayerControl(victim.Object);

		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = 25.0f;

		// Act
		role.HookMurderPlayer(local, victim.Object);
		bool targetAfterKill = system.IsTarget(1, 2);

		// Assert
		Assert.False(targetAfterKill);
		Assert.Equal(20.0f, local.killTimer, precision: 4);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenTargetExiled_ClearsTarget()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(1);
		ExtremeRoleManager.GameRole[1] = role;
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(1, 2, 1);
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
		PlayerCache.AddPlayerControl(victim.Object);
		role.ResetOnMeetingStart();

		// Act
		role.ResetOnMeetingEnd(victimInfo.Object);
		bool targetAfterExile = system.IsTarget(1, 2);

		// Assert
		Assert.False(targetAfterExile);
	}

	[Fact]
	public void AllReset_ClearsPendingTargetSoUseAbilityReturnsFalse()
	{
		// Arrange
		BrokerRole role = createInitializedBroker(3);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		var (target, targetInfo) = RoleTestContext.CreatePlayerMock(2, "TargetCrew", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, targetInfo.Object);
		PlayerCache.AddPlayerControl(target.Object);
		role.IsAbilityUse();

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);
		bool usedAfterReset = role.UseAbility();

		// Assert
		Assert.False(usedAfterReset);
	}
}
