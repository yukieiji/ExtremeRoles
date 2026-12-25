using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TeleporterTests : IDisposable
{
	private readonly RoleTestContext context;

	public TeleporterTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Teleporter);
		Teleporter role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Teleporter.TeleporterOption, bool>(Teleporter.TeleporterOption.CanUseOtherPlayer));
		Assert.Equal(1, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(0, role.Loader.GetValue<Teleporter.TeleporterOption, int>(Teleporter.TeleporterOption.InitAbilityNum));
	}

	[Fact]
	public void TeleporterAbilityBehavior_TryUseAbility_ReducesCountOnlyWhenFlagged()
	{
		// Arrange
		Mock<Sprite> spriteMock = new(IntPtr.Zero);
		bool abilityResult = true;
		Teleporter.TeleporterAbilityBehavior behavior = new(
			"SetPortal",
			spriteMock.Object,
			() => true,
			() => abilityResult);
		behavior.Initialize(this.context.KillButtonMock.Object);
		behavior.SetAbilityCount(2);

		// Act (flag false)
		behavior.IsReduceAbilityCount = false;
		bool usedFirst = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState stateAfterFirst);
		int countAfterFirst = behavior.AbilityCount;

		// Act (flag true)
		behavior.IsReduceAbilityCount = true;
		bool usedSecond = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState stateAfterSecond);
		int countAfterSecond = behavior.AbilityCount;

		// Assert
		Assert.True(usedFirst);
		Assert.Equal(AbilityState.CoolDown, stateAfterFirst);
		Assert.Equal(2, countAfterFirst);
		Assert.True(usedSecond);
		Assert.Equal(AbilityState.CoolDown, stateAfterSecond);
		Assert.Equal(1, countAfterSecond);
		Assert.False(behavior.IsReduceAbilityCount);
	}

	[Fact]
	public void TeleporterAbilityBehavior_TryUseAbility_ReturnsFalseWhenNotReadyTimerPositiveOrCountZero()
	{
		// Arrange
		Mock<Sprite> spriteMock = new(IntPtr.Zero);
		Teleporter.TeleporterAbilityBehavior behavior = new(
			"SetPortal",
			spriteMock.Object,
			() => true,
			() => true);
		behavior.Initialize(this.context.KillButtonMock.Object);
		behavior.SetAbilityCount(1);

		// Act
		bool timerPositive = behavior.TryUseAbility(1.0f, AbilityState.Ready, out AbilityState s1);
		bool notReady = behavior.TryUseAbility(0f, AbilityState.CoolDown, out AbilityState s2);
		behavior.SetAbilityCount(0);
		bool countZero = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState s3);

		// Assert
		Assert.False(timerPositive);
		Assert.Equal(AbilityState.Ready, s1);
		Assert.False(notReady);
		Assert.Equal(AbilityState.CoolDown, s2);
		Assert.False(countZero);
		Assert.Equal(AbilityState.Ready, s3);
	}

	[Fact]
	public void TeleporterAbilityBehavior_Update_TransitionsCorrectly()
	{
		// Arrange
		Mock<Sprite> spriteMock = new(IntPtr.Zero);
		Teleporter.TeleporterAbilityBehavior behavior = new(
			"SetPortal",
			spriteMock.Object,
			() => true,
			() => true);
		behavior.Initialize(this.context.KillButtonMock.Object);
		behavior.SetAbilityCount(1);

		// Act
		AbilityState afterSet = behavior.Update(AbilityState.Ready);
		AbilityState activating = behavior.Update(AbilityState.Activating);
		AbilityState steadyPositive = behavior.Update(AbilityState.Ready);
		behavior.SetAbilityCount(0);
		_ = behavior.Update(AbilityState.Ready);
		AbilityState steadyZero = behavior.Update(AbilityState.Ready);

		// Assert
		Assert.Equal(AbilityState.CoolDown, afterSet);
		Assert.Equal(AbilityState.Activating, activating);
		Assert.Equal(AbilityState.Ready, steadyPositive);
		Assert.Equal(AbilityState.None, steadyZero);
	}

	[Fact]
	public void TeleporterAbilityBehavior_IsUse_RespectsCanUseAndCount()
	{
		// Arrange
		Mock<Sprite> spriteMock = new(IntPtr.Zero);
		bool canUseFlag = true;
		Teleporter.TeleporterAbilityBehavior behavior = new(
			"SetPortal",
			spriteMock.Object,
			() => canUseFlag,
			() => true);
		behavior.Initialize(this.context.KillButtonMock.Object);
		behavior.SetAbilityCount(1);

		// Act
		bool ok = behavior.IsUse();
		canUseFlag = false;
		bool blockedByPredicate = behavior.IsUse();
		canUseFlag = true;
		behavior.SetAbilityCount(0);
		bool blockedByCount = behavior.IsUse();

		// Assert
		Assert.True(ok);
		Assert.False(blockedByPredicate);
		Assert.False(blockedByCount);
	}

	[Fact]
	public void IsAbilityUse_ReturnsExpectedValueByCommonUse()
	{
		// Arrange
		Teleporter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void CreateAbility_RoleAbilityInit_IncreaseCount_AndBehaviorHelpers_CoverBranches()
	{
		// Arrange
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Teleporter);
		Teleporter role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act - uninitialized RoleAbilityInit returns cleanly
		role.RoleAbilityInit();
		role.CreateAbility();
		int beforeCount = ((ICountBehavior)role.Button!.Behavior).AbilityCount;
		role.IncreaseAbilityCount();
		int afterCount = ((ICountBehavior)role.Button.Behavior).AbilityCount;
		role.IntroBeginSetUp();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Act - behavior extra methods
		var behavior = new Teleporter.TeleporterAbilityBehavior("Portal", new Mock<Sprite>(IntPtr.Zero).Object, () => true, () => false);
		behavior.Initialize(this.context.KillButtonMock.Object);
		behavior.SetCountText("cnt_{0}");
		behavior.SetButtonTextFormat("fmt_{0}");
		behavior.SetAbilityCount(1);
		bool failedUse = behavior.TryUseAbility(0f, AbilityState.Ready, out _);
		behavior.AbilityOff();
		behavior.ForceAbilityOff();

		// Assert
		Assert.NotNull(role.Button);
		Assert.Equal(beforeCount + 1, afterCount);
		Assert.False(failedUse);
	}
}
