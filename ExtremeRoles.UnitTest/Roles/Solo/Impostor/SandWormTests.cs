using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SandWormTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockVentget_currentVentHelper? previousCurrentVentHelper;

	public SandWormTests()
	{
		this.previousCurrentVentHelper = MockVentget_currentVentHelper.Instance;
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.LocalPlayerMock.SetupGet(p => p.myTasks)
			.Returns(RoleTestContext.CreateIl2CppListMock<PlayerTask>().Object);
		Mock<MockVentget_currentVentHelper> ventHelper = new();
		ventHelper.Setup(h => h.Invoke()).Returns((Vent)null!);
		MockVentget_currentVentHelper.Instance = ventHelper.Object;
	}

	public void Dispose()
	{
		MockVentget_currentVentHelper.Instance = this.previousCurrentVentHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.SandWorm);
		SandWorm role = createInitializedSandWorm();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
		Assert.True(role.HasOtherKillCool);
	}

	[Fact]
	public void TryRolePlayerKillTo_AppliesPenaltyWhenLightsOn_AndBonusWhenLightsOff()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		float initCool = role.KillCoolTime;

		// Act - lights on -> penalty
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		float afterPenalty = role.KillCoolTime;

		// Act - lights off -> bonus
		Mock<PlayerTask> lightTask = new(IntPtr.Zero);
		lightTask.SetupGet(t => t.TaskType).Returns(TaskTypes.FixLights);
		this.context.LocalPlayerMock.SetupGet(p => p.myTasks)
			.Returns(RoleTestContext.CreateIl2CppListMock(lightTask.Object).Object);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		float afterBonus = role.KillCoolTime;

		// Assert
		Assert.True(afterPenalty > initCool);
		Assert.True(afterBonus < afterPenalty);
	}

	[Fact]
	public void Behavior_AndActivator_CoverStateTransitions()
	{
		// Arrange
		this.context.LocalPlayerMock.SetupGet(p => p.IsKillTimerEnabled).Returns(true);
		SandWorm.AssaultButtonAutoActivator activator = new();
		bool activeResult = activator.IsActive();
		this.context.LocalPlayerMock.SetupGet(p => p.IsKillTimerEnabled).Returns(false);
		bool inactiveResult = activator.IsActive();
		bool used = false;
		SandWorm.SandWormAbilityBehavior behavior = new(
			"assault",
			new Mock<Sprite>(IntPtr.Zero).Object,
			() => true,
			() =>
			{
				used = true;
				return true;
			});

		// Act
		ExtremeRoles.Module.Ability.AbilityState stopState = behavior.Update(ExtremeRoles.Module.Ability.AbilityState.Ready);
		bool timerBlocked = behavior.TryUseAbility(5.0f, ExtremeRoles.Module.Ability.AbilityState.Ready, out _);
		bool notReadyBlocked = behavior.TryUseAbility(0.0f, ExtremeRoles.Module.Ability.AbilityState.CoolDown, out _);
		bool tryUsed = behavior.TryUseAbility(0.0f, ExtremeRoles.Module.Ability.AbilityState.Ready, out var nextState);
		behavior.Initialize(null!);
		behavior.AbilityOff();
		behavior.ForceAbilityOff();

		// Act - lights off restores previous state
		Mock<PlayerTask> lightTask = new(IntPtr.Zero);
		lightTask.SetupGet(t => t.TaskType).Returns(TaskTypes.FixLights);
		this.context.LocalPlayerMock.SetupGet(p => p.myTasks)
			.Returns(RoleTestContext.CreateIl2CppListMock(lightTask.Object).Object);
		ExtremeRoles.Module.Ability.AbilityState restoredState = behavior.Update(ExtremeRoles.Module.Ability.AbilityState.Stop);
		ExtremeRoles.Module.Ability.AbilityState keepReadyState = behavior.Update(ExtremeRoles.Module.Ability.AbilityState.Ready);

		// Act - ability returning false keeps state
		SandWorm.SandWormAbilityBehavior failBehavior = new(
			"fail",
			new Mock<Sprite>(IntPtr.Zero).Object,
			() => false,
			() => false);
		bool failResult = failBehavior.TryUseAbility(0.0f, ExtremeRoles.Module.Ability.AbilityState.Ready, out var failNext);

		// Assert
		Assert.Equal(ExtremeRoles.Module.Ability.AbilityState.Stop, stopState);
		Assert.Equal(ExtremeRoles.Module.Ability.AbilityState.Ready, restoredState);
		Assert.Equal(ExtremeRoles.Module.Ability.AbilityState.Ready, keepReadyState);
		Assert.False(timerBlocked);
		Assert.False(notReadyBlocked);
		Assert.False(failResult);
		Assert.Equal(ExtremeRoles.Module.Ability.AbilityState.Ready, failNext);
		Assert.True(tryUsed);
		Assert.True(used);
		Assert.Equal(ExtremeRoles.Module.Ability.AbilityState.CoolDown, nextState);
		Assert.True(behavior.IsUse());
		Assert.True(activeResult);
		Assert.False(inactiveResult);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_WhenInVentWithNearbyTarget_AssultsAndReducesKillCool()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();
		Mock<Transform> ventTf = new(IntPtr.Zero);
		ventTf.SetupGet(t => t.position).Returns(Vector3.zero);
		Mock<Vent> ventMock = new(IntPtr.Zero);
		ventMock.SetupGet(v => v.Id).Returns(1);
		ventMock.SetupGet(v => v.name).Returns("NormalVent");
		ventMock.SetupGet(v => v.transform).Returns(ventTf.Object);
		Mock<MockVentget_currentVentHelper> ventHelper = new();
		ventHelper.Setup(h => h.Invoke()).Returns(ventMock.Object);
		MockVentget_currentVentHelper.Instance = ventHelper.Object;

		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(true);
		this.context.LocalPlayerMock.SetupGet(p => p.killTimer).Returns(12.0f);
		Mock<ShipStatus> shipMock = new(IntPtr.Zero);
		shipMock.SetupGet(s => s.AllVents).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Vent>([ventMock.Object]));
		this.context.SetShipStatus(shipMock.Object);

		var (victimMock, victimInfoMock) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, victimInfoMock.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, victimMock.Object);
		role.KillCoolTime = 15.0f;
		float initCool = role.KillCoolTime;
		this.context.ResetRpcBuffers();

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();

		// Assert
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(role.KillCoolTime < initCool);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void IsAbilityUse_AndMeetingResets_ReturnFalseOutsideVent()
	{
		// Arrange
		SandWorm role = createInitializedSandWorm();
		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(false);

		// Act
		bool canUse = role.IsAbilityUse();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.False(canUse);
	}

	private static SandWorm createInitializedSandWorm()
	{
		SandWorm role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
