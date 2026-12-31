using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.Ability.Factory;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface.Status;
using ExtremeRoles.Roles.Combination.Broker;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Broker;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BrokerAbilityHandlerTests : IDisposable
{
	private sealed class FakeImpostorStatus(bool isFakeImpostor) : IStatusModel, IFakeImpostorStatus
	{
		public bool IsFakeImpostor { get; } = isFakeImpostor;
	}

	private sealed class FakeImpostorCrewRole(bool isFakeImpostor) : SingleRoleBase(
		RoleArgs.BuildCrewmate(
			ExtremeRoleId.SpecialCrew,
			Color.white))
	{
		private readonly FakeImpostorStatus status = new(isFakeImpostor);

		public override IStatusModel? Status => this.status;

		protected override void CreateSpecificOption(
			AutoParentSetOptionCategoryFactory factory)
		{
		}

		protected override void RoleSpecificInit()
		{
		}
	}

	private static readonly FieldInfo buttonStateField = typeof(ExtremeAbilityButton)
		.GetField("<State>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo buttonTimerField = typeof(ExtremeAbilityButton)
		.GetField("<Timer>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly Mock<ShipStatus> shipMock;
	private readonly Mock<NetworkedPlayerInfo> localInfoMock;

	public BrokerAbilityHandlerTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.shipMock = new Mock<ShipStatus>(IntPtr.Zero);
			this.context.SetShipStatus(this.shipMock.Object);
			this.localInfoMock = this.context.LocalPlayerInfoMock;
			this.context.SetupGameData(this.localInfoMock.Object);
			this.context.ClientMock.SetupGet(c => c.AmHost).Returns(true);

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
		this.context.Dispose();
	}

	private static BrokerConfig createConfig(
		float wantedRange,
		bool isExcludeFakeImpostor,
		float killCoolReduce,
		float abilityCoolReduce,
		int addAbilityCount)
	{
		return new BrokerConfig(
			WantedRange: wantedRange,
			IsExcludeFakeImpostor: isExcludeFakeImpostor,
			KillCoolReduceTime: killCoolReduce,
			AbilityCoolReduceTime: abilityCoolReduce,
			AddAbilityCount: addAbilityCount,
			IsShowArrow: false,
			ArrowUpdateCycle: 10.0f);
	}

	private static BrokerRole createBrokerRole(int gameControlId)
	{
		BrokerRole role = new();
		role.SetControlId(gameControlId);
		return role;
	}

	private static ExtremeAbilityButton createCountButton(
		AbilityState state,
		float timer,
		int initialCount)
	{
		Sprite sprite = new Mock<Sprite>(IntPtr.Zero).Object;
		ExtremeAbilityButton button = RoleAbilityFactory.CreateCountAbility(
			"BrokerTest",
			sprite,
			() => true,
			() => true);
		CountBehavior behavior = (CountBehavior)button.Behavior;
		behavior.SetAbilityCount(initialCount);
		behavior.Update(state);
		buttonStateField.SetValue(button, state);
		buttonTimerField.SetValue(button, timer);
		return button;
	}

	private static ExtremeAbilityButton createReusableButton(
		AbilityState state,
		float timer)
	{
		Sprite sprite = new Mock<Sprite>(IntPtr.Zero).Object;
		ExtremeAbilityButton button = RoleAbilityFactory.CreateReusableAbility(
			"BrokerTest",
			sprite,
			() => true,
			() => true);
		buttonStateField.SetValue(button, state);
		buttonTimerField.SetValue(button, timer);
		return button;
	}

	[Theory]
	[InlineData(10.0f, 3.0f, 7.0f)]
	[InlineData(2.0f, 5.0f, 0.1f)]
	[InlineData(10.0f, 0.0f, 10.0f)]
	[InlineData(10.0f, -1.0f, 10.0f)]
	[InlineData(0.05f, 3.0f, 0.05f)]
	[InlineData(0.1f, 3.0f, 0.1f)]
	public void CalculateReducedCooldown_ReturnsExpectedValue(
		float currentCooldown,
		float reduceTime,
		float expected)
	{
		// Act
		float result = BrokerAbilityHandler.CalculateReducedCooldown(currentCooldown, reduceTime);

		// Assert
		Assert.Equal(expected, result, precision: 4);
	}

	[Fact]
	public void ApplyAbilityButtonBonus_CoolDownCountButton_ReducesCooldownAndAddsCount()
	{
		// Arrange
		ExtremeAbilityButton button = createCountButton(AbilityState.CoolDown, 12.0f, 2);
		CountBehavior behavior = (CountBehavior)button.Behavior;

		// Act
		BrokerAbilityHandler.ApplyAbilityButtonBonus(button, 5.0f, 3);
		int count = behavior.AbilityCount;
		float timer = button.Timer;
		AbilityState state = button.State;

		// Assert
		Assert.Equal(5, count);
		Assert.Equal(7.0f, timer, precision: 4);
		Assert.Equal(AbilityState.CoolDown, state);
	}

	[Fact]
	public void ApplyAbilityButtonBonus_CoolDownAtMinCooldown_KeepsTimerUnchanged()
	{
		// Arrange
		ExtremeAbilityButton button = createCountButton(AbilityState.CoolDown, BrokerAbilityHandler.MinCooldown, 1);

		// Act
		BrokerAbilityHandler.ApplyAbilityButtonBonus(button, 5.0f, 0);
		float timer = button.Timer;

		// Assert
		Assert.Equal(BrokerAbilityHandler.MinCooldown, timer, precision: 4);
	}

	[Fact]
	public void ApplyAbilityButtonBonus_ReadyCountButton_AddsCountUsingChargerBehavior()
	{
		// Arrange
		ExtremeAbilityButton button = createCountButton(AbilityState.Ready, 0.0f, 1);
		CountBehavior behavior = (CountBehavior)button.Behavior;

		// Act
		BrokerAbilityHandler.ApplyAbilityButtonBonus(button, 5.0f, 2);
		int count = behavior.AbilityCount;

		// Assert
		Assert.Equal(3, count);
	}

	[Fact]
	public void ApplyAbilityButtonBonus_NoneCountButton_AddsCountWithoutReducingTimer()
	{
		// Arrange
		ExtremeAbilityButton button = createCountButton(AbilityState.None, 0.0f, 0);
		CountBehavior behavior = (CountBehavior)button.Behavior;

		// Act
		BrokerAbilityHandler.ApplyAbilityButtonBonus(button, 5.0f, 2);
		int count = behavior.AbilityCount;
		float timer = button.Timer;

		// Assert
		Assert.Equal(2, count);
		Assert.Equal(0.0f, timer, precision: 4);
	}

	[Fact]
	public void ApplyAbilityButtonBonus_ZeroReduceTimeOnReusableButton_LeavesTimerUnchanged()
	{
		// Arrange
		ExtremeAbilityButton button = createReusableButton(AbilityState.CoolDown, 9.0f);

		// Act
		BrokerAbilityHandler.ApplyAbilityButtonBonus(button, 0.0f, 2);
		float timer = button.Timer;

		// Assert
		Assert.Equal(9.0f, timer, precision: 4);
	}

	[Fact]
	public void ApplyAbilityButtonBonus_PositiveReduceTimeOnReusableButton_ReducesTimer()
	{
		// Arrange
		ExtremeAbilityButton button = createReusableButton(AbilityState.CoolDown, 9.0f);

		// Act
		BrokerAbilityHandler.ApplyAbilityButtonBonus(button, 4.0f, 0);
		float timer = button.Timer;

		// Assert
		Assert.Equal(5.0f, timer, precision: 4);
	}

	[Fact]
	public void OnMurderPlayer_WhenLocalRoleHasNullButton_StillReducesKillTimerAndClearsTarget()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(1, 3, 2);
		BrokerStatusModel status = new(createConfig(3.0f, true, 6.0f, 4.0f, 2), system);
		BrokerAbilityHandler handler = new(status);

		BrokerRole localRole = createBrokerRole(1);
		localRole.Button = null;
		ExtremeRoleManager.GameRole[1] = localRole;

		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = 20.0f;
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);

		// Act
		bool handled = handler.OnMurderPlayer(1, local, local, victim.Object);
		bool targetExistsAfter = system.TryGetTarget(1, out _);

		// Assert
		Assert.True(handled);
		Assert.False(targetExistsAfter);
		Assert.Equal(14.0f, local.killTimer, precision: 4);
	}

	[Fact]
	public void TryFindTarget_WhenSourcePlayerIsNull_ReturnsFalse()
	{
		// Arrange
		BrokerSystem system = new();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		BrokerRole role = createBrokerRole(1);

		// Act
		bool found = handler.TryFindTarget(1, null!, role, out PlayerControl? target);

		// Assert
		Assert.False(found);
		Assert.Null(target);
	}

	[Fact]
	public void TryFindTarget_WhenNoCandidatesInRange_ReturnsFalse()
	{
		// Arrange
		BrokerSystem system = new();
		BrokerStatusModel status = new(createConfig(1.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		BrokerRole localRole = createBrokerRole(1);
		ExtremeRoleManager.GameRole[1] = localRole;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();

		var (p2, info2) = RoleTestContext.CreatePlayerMock(2, "Far", new Vector3(10.0f, 0.0f, 0.0f), false, false);
		this.context.SetupGameData(this.localInfoMock.Object, info2.Object);
		PlayerCache.AddPlayerControl(p2.Object);

		// Act
		bool found = handler.TryFindTarget(1, this.context.LocalPlayerMock.Object, localRole, out PlayerControl? target);

		// Assert
		Assert.False(found);
		Assert.Null(target);
	}

	[Fact]
	public void TryFindTarget_SkipsCurrentTargetAndSelectsNextClosestValidPlayer()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerStatusModel status = new(createConfig(5.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);

		BrokerRole localRole = createBrokerRole(1);
		ExtremeRoleManager.GameRole[1] = localRole;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();

		var (p2, info2) = RoleTestContext.CreatePlayerMock(2, "CurrentTarget", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		var (p3, info3) = RoleTestContext.CreatePlayerMock(3, "NextTarget", new Vector3(2.0f, 0.0f, 0.0f), false, false);
		this.context.SetupGameData(this.localInfoMock.Object, info2.Object, info3.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		PlayerCache.AddPlayerControl(p3.Object);

		// Act
		bool found = handler.TryFindTarget(1, this.context.LocalPlayerMock.Object, localRole, out PlayerControl? target);

		// Assert
		Assert.True(found);
		Assert.Same(p3.Object, target);
	}

	[Fact]
	public void TryFindTarget_IncludesFakeImpostorEvenWhenExcludeEnabled()
	{
		// Arrange
		BrokerSystem system = new();
		BrokerStatusModel status = new(createConfig(5.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);

		BrokerRole localRole = createBrokerRole(1);
		ExtremeRoleManager.GameRole[1] = localRole;
		ExtremeRoleManager.GameRole[2] = new FakeImpostorCrewRole(true);

		var (p2, info2) = RoleTestContext.CreatePlayerMock(2, "Madmate", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		this.context.SetupGameData(this.localInfoMock.Object, info2.Object);
		PlayerCache.AddPlayerControl(p2.Object);

		// Act
		bool found = handler.TryFindTarget(1, this.context.LocalPlayerMock.Object, localRole, out PlayerControl? target);

		// Assert
		Assert.True(found);
		Assert.Same(p2.Object, target);
	}

	[Fact]
	public void TryFindTarget_WhenOnlyCurrentTargetInRange_ReturnsFalse()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 2, 1);
		BrokerStatusModel status = new(createConfig(5.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);

		BrokerRole localRole = createBrokerRole(1);
		ExtremeRoleManager.GameRole[1] = localRole;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();

		var (p2, info2) = RoleTestContext.CreatePlayerMock(2, "CurrentTarget", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		this.context.SetupGameData(this.localInfoMock.Object, info2.Object);
		PlayerCache.AddPlayerControl(p2.Object);

		// Act
		bool found = handler.TryFindTarget(1, this.context.LocalPlayerMock.Object, localRole, out PlayerControl? target);

		// Assert
		Assert.False(found);
		Assert.Null(target);
	}

	[Fact]
	public void ExecuteWanted_ValidTarget_SendsHostRpcAndReturnsTrue()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = createBrokerRole(5);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (target, _) = RoleTestContext.CreatePlayerMock(3, "Crew", Vector3.zero, false, false);

		// Act
		bool executed = handler.ExecuteWanted(5, this.context.LocalPlayerMock.Object, target.Object);
		byte[] bytes = [.. this.context.LastSentSystemBytes];
		int[] packed = [.. this.context.LastSentSystemPackedInts];

		// Assert
		Assert.True(executed);
		Assert.Equal([(byte)ExtremeSystemType.BrokerSystem, (byte)BrokerSystem.Ops.SetTarget, (byte)3], bytes);
		Assert.Equal([5], packed);
	}

	[Fact]
	public void ExecuteWanted_FakeImpostorWhenExcludeEnabled_MissesWithoutChangingTargetOrSendingRpc()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = createBrokerRole(5);
		ExtremeRoleManager.GameRole[3] = new FakeImpostorCrewRole(true);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(5, 2, 1);
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (fakeTarget, _) = RoleTestContext.CreatePlayerMock(3, "FakeImp", Vector3.zero, false, false);
		this.context.ResetRpcBuffers();

		// Act
		bool executed = handler.ExecuteWanted(5, this.context.LocalPlayerMock.Object, fakeTarget.Object);
		bool oldTargetStillSet = system.IsTarget(5, 2);
		bool fakeTargetSet = system.IsTarget(5, 3);
		int sentBytesCount = this.context.LastSentSystemBytes.Count;

		// Assert
		Assert.True(executed);
		Assert.True(oldTargetStillSet);
		Assert.False(fakeTargetSet);
		Assert.Equal(0, sentBytesCount);
	}

	[Fact]
	public void ExecuteWanted_FakeImpostorWhenExcludeDisabled_SetsTargetAndSendsRpc()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = createBrokerRole(5);
		ExtremeRoleManager.GameRole[3] = new FakeImpostorCrewRole(true);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createConfig(3.0f, false, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (fakeTarget, _) = RoleTestContext.CreatePlayerMock(3, "FakeImp", Vector3.zero, false, false);

		// Act
		bool executed = handler.ExecuteWanted(5, this.context.LocalPlayerMock.Object, fakeTarget.Object);
		bool fakeTargetSet = system.IsTarget(5, 3);

		// Assert
		Assert.True(executed);
		Assert.True(fakeTargetSet);
	}

	[Theory]
	[InlineData(true, false, false, false)]
	[InlineData(false, true, false, false)]
	[InlineData(false, false, true, false)]
	[InlineData(false, false, false, true)]
	public void ExecuteWanted_InvalidPlayerState_ReturnsFalse(
		bool assignerDead,
		bool assignerDisconnected,
		bool targetDead,
		bool targetDisconnected)
	{
		// Arrange
		BrokerSystem system = new();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (assigner, _) = RoleTestContext.CreatePlayerMock(1, "Assigner", Vector3.zero, assignerDead, assignerDisconnected);
		var (target, _) = RoleTestContext.CreatePlayerMock(3, "Target", Vector3.zero, targetDead, targetDisconnected);

		// Act
		bool executed = handler.ExecuteWanted(1, assigner.Object, target.Object);

		// Assert
		Assert.False(executed);
	}

	[Fact]
	public void ExecuteWanted_WhenTargetAlreadySet_ReturnsFalse()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 3, 2);
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (assigner, _) = RoleTestContext.CreatePlayerMock(1, "Assigner", Vector3.zero, false, false);
		var (target, _) = RoleTestContext.CreatePlayerMock(3, "Target", Vector3.zero, false, false);

		// Act
		bool executed = handler.ExecuteWanted(1, assigner.Object, target.Object);

		// Assert
		Assert.False(executed);
	}

	[Theory]
	[InlineData(true, false, false)]
	[InlineData(false, true, false)]
	[InlineData(false, false, true)]
	public void OnMurderPlayer_WhenAnyArgumentIsNull_ReturnsFalse(
		bool nullLocal,
		bool nullKiller,
		bool nullTarget)
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 3, 2);
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 1), system);
		BrokerAbilityHandler handler = new(status);
		PlayerControl player = this.context.LocalPlayerMock.Object;
		PlayerControl localArg = nullLocal ? null! : player;
		PlayerControl killerArg = nullKiller ? null! : player;
		PlayerControl targetArg = nullTarget ? null! : player;

		// Act
		bool handled = handler.OnMurderPlayer(1, localArg, killerArg, targetArg);

		// Assert
		Assert.False(handled);
	}

	[Fact]
	public void OnMurderPlayer_WhenNoTargetSet_ReturnsFalseWithoutBonus()
	{
		// Arrange
		BrokerSystem system = new();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 1), system);
		BrokerAbilityHandler handler = new(status);
		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = 20.0f;
		var (other, _) = RoleTestContext.CreatePlayerMock(4, "Other", Vector3.zero, true, false);

		// Act
		bool result = handler.OnMurderPlayer(1, local, local, other.Object);

		// Assert
		Assert.False(result);
		Assert.Equal(20.0f, local.killTimer, precision: 4);
	}

	[Fact]
	public void OnMurderPlayer_WhenNonTargetKilled_ReturnsFalseWithoutBonusAndKeepsTarget()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(1, 3, 2);
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 1), system);
		BrokerAbilityHandler handler = new(status);
		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = 20.0f;
		var (other, _) = RoleTestContext.CreatePlayerMock(4, "Other", Vector3.zero, true, false);

		// Act
		bool result = handler.OnMurderPlayer(1, local, local, other.Object);
		bool targetStillSet = system.IsTarget(1, 3);

		// Assert
		Assert.False(result);
		Assert.Equal(20.0f, local.killTimer, precision: 4);
		Assert.True(targetStillSet);
	}

	[Fact]
	public void OnMurderPlayer_WhenPartnerKillsTarget_AppliesKillAndBothAbilityBonusesAndRequestsClear()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(1, 3, 2);
		BrokerStatusModel status = new(createConfig(3.0f, true, 6.0f, 4.0f, 2), system);
		BrokerAbilityHandler handler = new(status);

		BrokerRole localRole = createBrokerRole(1);
		localRole.Button = createReusableButton(AbilityState.CoolDown, 15.0f);
		localRole.CanHasAnotherRole = true;
		Commander anotherRole = new();
		anotherRole.Button = createCountButton(AbilityState.CoolDown, 10.0f, 1);
		localRole.SetAnotherRole(anotherRole);
		ExtremeRoleManager.GameRole[1] = localRole;

		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = 20.0f;
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);

		// Act
		bool handled = handler.OnMurderPlayer(1, local, local, victim.Object);
		bool targetExistsAfter = system.TryGetTarget(1, out _);
		float mainTimer = localRole.Button.Timer;
		float anotherTimer = anotherRole.Button.Timer;
		int anotherCount = ((CountBehavior)anotherRole.Button.Behavior).AbilityCount;
		byte[] clearBytes = [.. this.context.LastSentSystemBytes];

		// Assert
		Assert.True(handled);
		Assert.False(targetExistsAfter);
		Assert.Equal(14.0f, local.killTimer, precision: 4);
		Assert.Equal(11.0f, mainTimer, precision: 4);
		Assert.Equal(6.0f, anotherTimer, precision: 4);
		Assert.Equal(3, anotherCount);
		Assert.Equal([(byte)ExtremeSystemType.BrokerSystem, (byte)BrokerSystem.Ops.ClearTarget], clearBytes);
	}

	[Fact]
	public void OnMurderPlayer_WhenKillCoolReduceZeroOrTimerAtMin_LeavesKillTimerUnchanged()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(1, 3, 2);
		BrokerStatusModel status = new(createConfig(3.0f, true, 0.0f, 4.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		BrokerRole localRole = createBrokerRole(1);
		ExtremeRoleManager.GameRole[1] = localRole;
		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = 20.0f;
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);

		// Act
		bool handled = handler.OnMurderPlayer(1, local, local, victim.Object);

		// Assert
		Assert.True(handled);
		Assert.Equal(20.0f, local.killTimer, precision: 4);
	}

	[Fact]
	public void OnMurderPlayer_WhenKillTimerAtMinCooldown_LeavesKillTimerUnchanged()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(1, 3, 2);
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 0.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		BrokerRole localRole = createBrokerRole(1);
		ExtremeRoleManager.GameRole[1] = localRole;
		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = BrokerAbilityHandler.MinCooldown;
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);

		// Act
		bool handled = handler.OnMurderPlayer(1, local, local, victim.Object);

		// Assert
		Assert.True(handled);
		Assert.Equal(BrokerAbilityHandler.MinCooldown, local.killTimer, precision: 4);
	}

	[Fact]
	public void OnMurderPlayer_WhenAssignerKillsOwnTarget_ClearsTargetWithoutBonus()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(1, 3, 1);
		BrokerStatusModel status = new(createConfig(3.0f, true, 6.0f, 4.0f, 2), system);
		BrokerAbilityHandler handler = new(status);

		BrokerRole localRole = createBrokerRole(1);
		localRole.Button = createReusableButton(AbilityState.CoolDown, 15.0f);
		ExtremeRoleManager.GameRole[1] = localRole;

		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = 20.0f;
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);

		// Act
		bool handled = handler.OnMurderPlayer(1, local, local, victim.Object);
		bool targetExistsAfter = system.TryGetTarget(1, out _);

		// Assert
		Assert.True(handled);
		Assert.False(targetExistsAfter);
		Assert.Equal(20.0f, local.killTimer, precision: 4);
		Assert.Equal(15.0f, localRole.Button.Timer, precision: 4);
	}

	[Fact]
	public void OnMurderPlayer_WhenThirdPartyKillsTarget_ClearsTargetWithoutBonus()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(1, 3, 2);
		BrokerStatusModel status = new(createConfig(3.0f, true, 6.0f, 4.0f, 2), system);
		BrokerAbilityHandler handler = new(status);

		BrokerRole localRole = createBrokerRole(1);
		localRole.Button = createReusableButton(AbilityState.CoolDown, 15.0f);
		ExtremeRoleManager.GameRole[1] = localRole;

		PlayerControl local = this.context.LocalPlayerMock.Object;
		local.killTimer = 20.0f;
		var (killer, _) = RoleTestContext.CreatePlayerMock(9, "OtherKiller", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);

		// Act
		bool handled = handler.OnMurderPlayer(1, local, killer.Object, victim.Object);
		bool targetExistsAfter = system.TryGetTarget(1, out _);

		// Assert
		Assert.True(handled);
		Assert.False(targetExistsAfter);
		Assert.Equal(20.0f, local.killTimer, precision: 4);
		Assert.Equal(15.0f, localRole.Button.Timer, precision: 4);
	}

	[Fact]
	public void OnMeetingEnd_WhenNoTargetSet_ReturnsFalse()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);

		// Act
		bool cleared = handler.OnMeetingEnd(1, null);

		// Assert
		Assert.False(cleared);
	}

	[Fact]
	public void OnMeetingEnd_WhenOtherPlayerExiledAndTargetAlive_KeepsTarget()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (aliveTarget, _) = RoleTestContext.CreatePlayerMock(3, "Target", Vector3.zero, false, false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(4, "Other", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(aliveTarget.Object);
		system.SetTarget(1, 3, 2);

		// Act
		bool cleared = handler.OnMeetingEnd(1, otherInfo.Object);
		bool targetExists = system.IsTarget(1, 3);

		// Assert
		Assert.False(cleared);
		Assert.True(targetExists);
	}

	[Fact]
	public void OnMeetingEnd_WhenSkippedAndTargetAlive_KeepsTarget()
	{
		// Arrange
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (aliveTarget, _) = RoleTestContext.CreatePlayerMock(3, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(aliveTarget.Object);
		system.SetTarget(1, 3, 2);

		// Act
		bool cleared = handler.OnMeetingEnd(1, null);
		bool targetExists = system.IsTarget(1, 3);

		// Assert
		Assert.False(cleared);
		Assert.True(targetExists);
	}

	[Fact]
	public void OnMeetingEnd_WhenTargetExiled_ClearsTargetAndSendsRpc()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = createBrokerRole(1);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (aliveTarget, aliveInfo) = RoleTestContext.CreatePlayerMock(3, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(aliveTarget.Object);
		system.SetTarget(1, 3, 2);

		// Act
		bool cleared = handler.OnMeetingEnd(1, aliveInfo.Object);
		bool targetExists = system.IsTarget(1, 3);
		byte[] clearBytes = [.. this.context.LastSentSystemBytes];

		// Assert
		Assert.True(cleared);
		Assert.False(targetExists);
		Assert.Equal([(byte)ExtremeSystemType.BrokerSystem, (byte)BrokerSystem.Ops.ClearTarget], clearBytes);
	}

	[Theory]
	[InlineData(true, false)]
	[InlineData(false, true)]
	public void OnMeetingEnd_WhenTargetDeadOrDisconnected_ClearsTarget(bool isDead, bool disconnected)
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = createBrokerRole(1);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		var (invalidTarget, _) = RoleTestContext.CreatePlayerMock(5, "InvalidTarget", Vector3.zero, isDead, disconnected);
		PlayerCache.AddPlayerControl(invalidTarget.Object);
		system.SetTarget(1, 5, 2);

		// Act
		bool cleared = handler.OnMeetingEnd(1, null);
		bool targetExists = system.IsTarget(1, 5);

		// Assert
		Assert.True(cleared);
		Assert.False(targetExists);
	}

	[Fact]
	public void OnMeetingEnd_WhenTargetMissingFromCache_ClearsTarget()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = createBrokerRole(1);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createConfig(3.0f, true, 5.0f, 5.0f, 0), system);
		BrokerAbilityHandler handler = new(status);
		system.SetTarget(1, 99, 2);

		// Act
		bool cleared = handler.OnMeetingEnd(1, null);
		bool targetExists = system.IsTarget(1, 99);

		// Assert
		Assert.True(cleared);
		Assert.False(targetExists);
	}
}
