using System;
using System.Collections.Generic;
using System.Reflection;

using MonoMod.RuntimeDetour;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SupervisorTests : IDisposable
{
	private delegate void SetModeOrig(MapOptions self, MapOptions.Modes value);
	private delegate void SetModeHook(SetModeOrig orig, MapOptions self, MapOptions.Modes value);
	private delegate void SetBoolOrig(MapOptions self, bool value);
	private delegate void SetBoolHook(SetBoolOrig orig, MapOptions self, bool value);

	private static readonly FieldInfo chargeTimeField = typeof(Supervisor)
		.GetField("chargeTime", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly Mock<MapBehaviour> mapBehaviourMock;
	private readonly Mock<MockMapBehaviourget_InstanceHelper> mapHelperMock;
	private readonly MockMapBehaviourget_InstanceHelper? previousMapHelper;
	private readonly Mock<Sprite> adminSpriteMock;

	public SupervisorTests()
	{
		this.previousMapHelper = MockMapBehaviourget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.mapBehaviourMock = new Mock<MapBehaviour>(IntPtr.Zero);
			this.mapBehaviourMock.SetupGet(m => m.isActiveAndEnabled).Returns(false);
			this.mapBehaviourMock.Setup(m => m.Close());
			this.mapHelperMock = new Mock<MockMapBehaviourget_InstanceHelper>();
			this.mapHelperMock.Setup(h => h.Invoke()).Returns(this.mapBehaviourMock.Object);
			MockMapBehaviourget_InstanceHelper.Instance = this.mapHelperMock.Object;

			this.adminSpriteMock = new Mock<Sprite>(IntPtr.Zero);
			Mock<Il2CppSystem.Collections.Generic.Dictionary<ImageNames, UseButtonSettings>> fastUseMock = new(IntPtr.Zero);
			Mock<UseButtonSettings> adminSettingMock = new(IntPtr.Zero);
			adminSettingMock.SetupGet(s => s.Image).Returns(this.adminSpriteMock.Object);
			fastUseMock.Setup(d => d[It.IsAny<ImageNames>()]).Returns(adminSettingMock.Object);

			Mock<UseButton> useButtonMock = new(IntPtr.Zero);
			useButtonMock.SetupGet(b => b.fastUseSettings).Returns(fastUseMock.Object);
			useButtonMock.SetupGet(b => b.buttonLabelText).Returns(this.context.HudMock.Object.UseButton.buttonLabelText);
			useButtonMock.SetupGet(b => b.transform).Returns(this.context.KillButtonMock.Object.transform);
			this.context.HudMock.SetupGet(h => h.UseButton).Returns(useButtonMock.Object);
			this.context.HudMock.Setup(h => h.ToggleMapVisible(It.IsAny<MapOptions>()));
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockMapBehaviourget_InstanceHelper.Instance = this.previousMapHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Supervisor);
		Supervisor role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Supervisor.SuperviosrOption, bool>(Supervisor.SuperviosrOption.IsBoostTask));
		Assert.Equal(100, role.Loader.GetValue<Supervisor.SuperviosrOption, int>(Supervisor.SuperviosrOption.TaskGage));
		Assert.Equal(3.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime));
	}

	[Fact]
	public void CreateAbility_CreatesBatteryButtonWithCrewmateLabel()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.IsType<BatteryBehavior>(role.Button!.Behavior);
		Assert.Same(this.context.CrewmateLabelMaterialMock.Object, this.context.ButtonLabelTextMock.Object.fontMaterial);
	}

	[Fact]
	public void IsAbilityActive_WhenButtonIsNull_ReturnsFalse()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);

		// Act
		bool active = role.IsAbilityActive;

		// Assert
		Assert.False(active);
	}

	[Fact]
	public void IsAbilityUse_WhenMapClosed_ReturnsTrue()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		this.mapBehaviourMock.SetupGet(m => m.isActiveAndEnabled).Returns(false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenMapActive_ReturnsFalse()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		this.mapBehaviourMock.SetupGet(m => m.isActiveAndEnabled).Returns(true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenMapNull_ReturnsTrue()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		this.mapHelperMock.Setup(h => h.Invoke()).Returns((MapBehaviour)null!);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsOpen_WhenMapActive_ReturnsTrue()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		this.mapBehaviourMock.SetupGet(m => m.isActiveAndEnabled).Returns(true);

		// Act
		bool open = role.IsOpen();

		// Assert
		Assert.True(open);
	}

	[Fact]
	public void IsOpen_WhenMapInactive_ReturnsFalse()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		this.mapBehaviourMock.SetupGet(m => m.isActiveAndEnabled).Returns(false);

		// Act
		bool open = role.IsOpen();

		// Assert
		Assert.False(open);
	}

	[Fact]
	public void UseAbility_TogglesMapVisibleWithExpectedOptionsAndReturnsTrue()
	{
		// Arrange
		MapOptions.Modes? capturedMode = null;
		bool? capturedAllowMovement = null;
		bool? capturedShowLive = null;
		bool? capturedIncludeDead = null;
		MapOptions? passedOptions = null;

		using Hook modeHook = new(
			typeof(MapOptions).GetMethod("set_Mode", BindingFlags.Public | BindingFlags.Instance)!,
			new SetModeHook((_, _, val) => capturedMode = val));
		using Hook moveHook = new(
			typeof(MapOptions).GetMethod("set_AllowMovementWhileMapOpen", BindingFlags.Public | BindingFlags.Instance)!,
			new SetBoolHook((_, _, val) => capturedAllowMovement = val));
		using Hook liveHook = new(
			typeof(MapOptions).GetMethod("set_ShowLivePlayerPosition", BindingFlags.Public | BindingFlags.Instance)!,
			new SetBoolHook((_, _, val) => capturedShowLive = val));
		using Hook deadHook = new(
			typeof(MapOptions).GetMethod("set_IncludeDeadBodies", BindingFlags.Public | BindingFlags.Instance)!,
			new SetBoolHook((_, _, val) => capturedIncludeDead = val));

		this.context.HudMock
			.Setup(h => h.ToggleMapVisible(It.IsAny<MapOptions>()))
			.Callback((MapOptions opts) => passedOptions = opts);

		Supervisor role = createInitializedSupervisor(false, 0);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.NotNull(passedOptions);
		Assert.Equal(MapOptions.Modes.CountOverlay, capturedMode);
		Assert.True(capturedAllowMovement);
		Assert.True(capturedShowLive);
		Assert.True(capturedIncludeDead);
	}

	[Fact]
	public void CleanUp_WhenMapExists_ClosesMap()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);

		// Act
		role.CleanUp();

		// Assert
		this.mapBehaviourMock.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void CleanUp_WhenMapIsNull_DoesNotCallCloseOnPreviousMap()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		this.mapHelperMock.Setup(h => h.Invoke()).Returns((MapBehaviour)null!);

		// Act
		role.CleanUp();

		// Assert
		this.mapBehaviourMock.Verify(m => m.Close(), Times.Never);
	}

	[Fact]
	public void Update_WhenBoostEnabledAndTaskGageReached_SetsBoostedTrueAndCreatesChargeTime()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(true, 0);
		role.CreateAbility();
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.Boosted);
		Assert.NotNull(chargeTimeField.GetValue(role));
	}

	[Fact]
	public void Update_WhenBoostEnabledAndTaskGageBelowThreshold_KeepsBoostedFalse()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(true, 10);
		role.CreateAbility();
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.False(role.Boosted);
	}

	[Fact]
	public void Update_WhenAbilityActive_ShowsChargeTimeText()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		role.CreateAbility();
		List<bool> activeCalls = [];
		TextMeshPro chargeTime = setupTrackedChargeTime(role, activeCalls);

		FieldInfo stateField = typeof(ExtremeRoles.Module.Ability.ExtremeAbilityButton)
			.GetField("<State>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;
		stateField.SetValue(role.Button, ExtremeRoles.Module.Ability.AbilityState.Activating);
		FieldInfo timerField = typeof(ExtremeRoles.Module.Ability.ExtremeAbilityButton)
			.GetField("<Timer>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;
		timerField.SetValue(role.Button, 2.3f);

		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 1, false, false);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.Equal("3", chargeTime.text);
		Assert.Equal([true], activeCalls);
	}

	[Fact]
	public void ResetOnMeetingStart_HidesChargeTimeWhenCreated()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		List<bool> activeCalls = [];
		setupTrackedChargeTime(role, activeCalls);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal([false], activeCalls);
	}

	private static TextMeshPro setupTrackedChargeTime(Supervisor role, List<bool> activeCalls)
	{
		Mock<GameObject> goMock = new(IntPtr.Zero);
		goMock.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool active) => activeCalls.Add(active));
		Mock<TextMeshPro> textMock = new(IntPtr.Zero);
		textMock.SetupGet(t => t.gameObject).Returns(goMock.Object);
		textMock.SetupProperty(t => t.text);
		chargeTimeField.SetValue(role, textMock.Object);
		return textMock.Object;
	}

	private Supervisor createInitializedSupervisor(bool isBoostTask, int taskGageSelection)
	{
		Supervisor role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Supervisor.SuperviosrOption.IsBoostTask, isBoostTask ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Supervisor.SuperviosrOption.TaskGage, taskGageSelection);
		role.Initialize();
		return role;
	}
}
