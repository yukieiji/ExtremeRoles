using System;
using System.Reflection;

using Moq;
using TMPro;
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
	private static readonly FieldInfo abilityCountTextField = typeof(Teleporter.TeleporterAbilityBehavior)
		.GetField("abilityCountText", BindingFlags.NonPublic | BindingFlags.Instance)!;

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
	public void TeleporterAbilityBehavior_TryUseAbility_WhenReduceFlagFalse_KeepsCount()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 2);
		behavior.IsReduceAbilityCount = false;

		// Act
		bool used = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.True(used);
		Assert.Equal(AbilityState.CoolDown, newState);
		Assert.Equal(2, behavior.AbilityCount);
	}

	[Fact]
	public void TeleporterAbilityBehavior_TryUseAbility_WhenReduceFlagTrue_DecrementsCountAndResetsFlag()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 2);
		behavior.IsReduceAbilityCount = true;

		// Act
		bool used = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.True(used);
		Assert.Equal(AbilityState.CoolDown, newState);
		Assert.Equal(1, behavior.AbilityCount);
		Assert.False(behavior.IsReduceAbilityCount);
	}

	[Fact]
	public void TeleporterAbilityBehavior_TryUseAbility_WhenAbilityCallbackReturnsFalse_ReturnsFalseAndKeepsState()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => false, 1);

		// Act
		bool used = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.False(used);
		Assert.Equal(AbilityState.Ready, newState);
		Assert.Equal(1, behavior.AbilityCount);
	}

	[Fact]
	public void TeleporterAbilityBehavior_TryUseAbility_WhenTimerPositive_ReturnsFalse()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);

		// Act
		bool used = behavior.TryUseAbility(1.0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.False(used);
		Assert.Equal(AbilityState.Ready, newState);
	}

	[Fact]
	public void TeleporterAbilityBehavior_TryUseAbility_WhenNotReady_ReturnsFalse()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);

		// Act
		bool used = behavior.TryUseAbility(0f, AbilityState.CoolDown, out AbilityState newState);

		// Assert
		Assert.False(used);
		Assert.Equal(AbilityState.CoolDown, newState);
	}

	[Fact]
	public void TeleporterAbilityBehavior_TryUseAbility_WhenCountZero_ReturnsFalse()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 0);

		// Act
		bool used = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.False(used);
		Assert.Equal(AbilityState.Ready, newState);
	}

	[Fact]
	public void TeleporterAbilityBehavior_Update_WhenNoneWithPositiveCount_ReturnsCoolDown()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);

		// Act
		AbilityState result = behavior.Update(AbilityState.None);

		// Assert
		Assert.Equal(AbilityState.CoolDown, result);
	}

	[Fact]
	public void TeleporterAbilityBehavior_Update_AfterSetAbilityCountWhenReady_ReturnsReady()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);
		behavior.SetAbilityCount(2);

		// Act
		AbilityState result = behavior.Update(AbilityState.Ready);

		// Assert
		Assert.Equal(AbilityState.Ready, result);
	}

	[Fact]
	public void TeleporterAbilityBehavior_Update_WhenActivating_ReturnsActivating()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);

		// Act
		AbilityState result = behavior.Update(AbilityState.Activating);

		// Assert
		Assert.Equal(AbilityState.Activating, result);
	}

	[Fact]
	public void TeleporterAbilityBehavior_Update_WhenSteadyWithPositiveCount_ReturnsCurrentState()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);

		// Act
		AbilityState result = behavior.Update(AbilityState.Ready);

		// Assert
		Assert.Equal(AbilityState.Ready, result);
	}

	[Fact]
	public void TeleporterAbilityBehavior_Update_WhenZeroCount_ReturnsNoneImmediately()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 0);

		// Act
		AbilityState result = behavior.Update(AbilityState.Ready);

		// Assert
		Assert.Equal(AbilityState.None, result);
	}

	[Fact]
	public void TeleporterAbilityBehavior_IsUse_WhenPredicateTrueAndCountPositive_ReturnsTrue()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);

		// Act
		bool result = behavior.IsUse();

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void TeleporterAbilityBehavior_IsUse_WhenPredicateFalse_ReturnsFalse()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => false, () => true, 1);

		// Act
		bool result = behavior.IsUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void TeleporterAbilityBehavior_IsUse_WhenCountZero_ReturnsFalse()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 0);

		// Act
		bool result = behavior.IsUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void TeleporterAbilityBehavior_SetCountText_UpdatesTextFormatUsedBySetAbilityCount()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);

		// Act
		behavior.SetCountText("cnt_{0}");
		behavior.SetAbilityCount(3);

		// Assert
		var countText = (TextMeshPro)abilityCountTextField.GetValue(behavior)!;
		Assert.Equal("cnt_{0}", countText.text);
	}

	[Fact]
	public void TeleporterAbilityBehavior_SetButtonTextFormat_UpdatesTextFormatUsedBySetAbilityCount()
	{
		// Arrange
		Teleporter.TeleporterAbilityBehavior behavior = createInitializedBehavior(() => true, () => true, 1);

		// Act
		behavior.SetButtonTextFormat("fmt_{0}");
		behavior.SetAbilityCount(4);

		// Assert
		var countText = (TextMeshPro)abilityCountTextField.GetValue(behavior)!;
		Assert.Equal("fmt_{0}", countText.text);
	}

	[Fact]
	public void IsAbilityUse_ReturnsExpectedValueByCommonUse()
	{
		// Arrange
		Teleporter role = createInitializedTeleporter();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void RoleAbilityInit_WhenButtonIsNull_LeavesButtonNull()
	{
		// Arrange
		Teleporter role = createInitializedTeleporter();

		// Act
		role.RoleAbilityInit();

		// Assert
		Assert.Null(role.Button);
	}

	[Fact]
	public void CreateAbility_CreatesTeleporterAbilityBehaviorButton()
	{
		// Arrange
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Teleporter);
		Teleporter role = createInitializedTeleporter();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.IsType<Teleporter.TeleporterAbilityBehavior>(role.Button!.Behavior);
	}

	[Fact]
	public void IncreaseAbilityCount_IncrementsBehaviorAbilityCount()
	{
		// Arrange
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Teleporter);
		Teleporter role = createInitializedTeleporter();
		role.CreateAbility();
		var countBehavior = (ICountBehavior)role.Button!.Behavior;
		int beforeCount = countBehavior.AbilityCount;

		// Act
		role.IncreaseAbilityCount();

		// Assert
		Assert.Equal(beforeCount + 1, countBehavior.AbilityCount);
	}

	private Teleporter.TeleporterAbilityBehavior createInitializedBehavior(
		Func<bool> canUse,
		Func<bool> ability,
		int initialCount)
	{
		Mock<Sprite> spriteMock = new(IntPtr.Zero);
		Teleporter.TeleporterAbilityBehavior behavior = new("SetPortal", spriteMock.Object, canUse, ability);
		behavior.Initialize(this.context.KillButtonMock.Object);
		behavior.SetAbilityCount(initialCount);
		return behavior;
	}

	private static Teleporter createInitializedTeleporter()
	{
		Teleporter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
