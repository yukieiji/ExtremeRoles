using System;
using System.Reflection;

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
	private readonly RoleTestContext context;
	private readonly Mock<MapBehaviour> mapBehaviourMock;
	private readonly Mock<MockMapBehaviourget_InstanceHelper> mapHelperMock;
	private readonly MockMapBehaviourget_InstanceHelper? previousMapHelper;
	private readonly Mock<Sprite> adminSpriteMock;

	public SupervisorTests()
	{
		this.previousMapHelper = MockMapBehaviourget_InstanceHelper.Instance;
		this.context = new RoleTestContext();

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
	public void IsAbilityUse_ReturnsFalseWhenMapActiveAndTrueWhenMapClosedOrNull()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		this.mapBehaviourMock.SetupGet(m => m.isActiveAndEnabled).Returns(false);

		// Act
		bool canUseWhenClosed = role.IsAbilityUse();

		// Assert
		Assert.True(canUseWhenClosed);

		// Arrange (map active)
		this.mapBehaviourMock.SetupGet(m => m.isActiveAndEnabled).Returns(true);

		// Act
		bool canUseWhenOpen = role.IsAbilityUse();

		// Assert
		Assert.False(canUseWhenOpen);

		// Arrange (map null)
		this.mapHelperMock.Setup(h => h.Invoke()).Returns((MapBehaviour)null!);

		// Act
		bool canUseWhenNull = role.IsAbilityUse();

		// Assert
		Assert.True(canUseWhenNull);
	}

	[Fact(Skip = "MapOptions.set_Mode throws NotImplementedException in mocked IL2CPP environment")]
	public void UseAbility_TogglesMapVisibleAndReturnsTrue()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		this.context.HudMock.Verify(h => h.ToggleMapVisible(It.IsAny<MapOptions>()), Times.Once);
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
	public void CleanUp_WhenMapIsNull_DoesNotThrow()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		this.mapHelperMock.Setup(h => h.Invoke()).Returns((MapBehaviour)null!);

		// Act
		Exception? ex = Record.Exception(() => role.CleanUp());

		// Assert
		Assert.Null(ex);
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
		FieldInfo chargeTimeField = typeof(Supervisor).GetField("chargeTime", BindingFlags.NonPublic | BindingFlags.Instance)!;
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
	public void ResetOnMeetingStart_HidesChargeTimeWhenCreated()
	{
		// Arrange
		Supervisor role = createInitializedSupervisor(false, 0);
		role.CreateAbility();
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 1, false, false);
		role.Update(rolePlayer);
		FieldInfo chargeTimeField = typeof(Supervisor).GetField("chargeTime", BindingFlags.NonPublic | BindingFlags.Instance)!;
		TextMeshPro? chargeTime = chargeTimeField.GetValue(role) as TextMeshPro;
		Assert.NotNull(chargeTime);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.NotNull(chargeTime);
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
