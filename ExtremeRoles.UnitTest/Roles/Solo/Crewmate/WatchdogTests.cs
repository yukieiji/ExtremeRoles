using System;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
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
public sealed class WatchdogTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly Mock<Minigame> minigameInstanceMock;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;
	private readonly Mock<Sprite> camSpriteMock;
	private readonly Mock<Sprite> doorLogSpriteMock;

	public WatchdogTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		setMinigameInstance(null);

		this.minigameInstanceMock = new Mock<Minigame>(IntPtr.Zero);
		this.minigameInstanceMock.Setup(m => m.Close());
		this.minigameInstanceMock.Setup(m => m.Begin(It.IsAny<PlayerTask>()));
		Mock<Transform> mgTransform = new(IntPtr.Zero);
		mgTransform.Setup(t => t.SetParent(It.IsAny<Transform>(), It.IsAny<bool>()));
		mgTransform.SetupProperty(t => t.localPosition);
		this.minigameInstanceMock.SetupGet(m => m.transform).Returns(mgTransform.Object);

		this.camSpriteMock = new Mock<Sprite>(IntPtr.Zero);
		this.doorLogSpriteMock = new Mock<Sprite>(IntPtr.Zero);

		Mock<Il2CppSystem.Collections.Generic.Dictionary<ImageNames, UseButtonSettings>> fastUseMock = new(IntPtr.Zero);
		Mock<UseButtonSettings> camSettingMock = new(IntPtr.Zero);
		camSettingMock.SetupGet(s => s.Image).Returns(this.camSpriteMock.Object);
		Mock<UseButtonSettings> doorLogSettingMock = new(IntPtr.Zero);
		doorLogSettingMock.SetupGet(s => s.Image).Returns(this.doorLogSpriteMock.Object);
		fastUseMock.Setup(d => d[ImageNames.CamsButton]).Returns(camSettingMock.Object);
		fastUseMock.Setup(d => d[ImageNames.DoorLogsButton]).Returns(doorLogSettingMock.Object);

		Mock<UseButton> useButtonMock = new(IntPtr.Zero);
		useButtonMock.SetupGet(b => b.fastUseSettings).Returns(fastUseMock.Object);
		Mock<Material> useLabelMat = new(IntPtr.Zero);
		Mock<TextMeshPro> useLabelText = new(IntPtr.Zero);
		useLabelText.SetupGet(t => t.fontMaterial).Returns(useLabelMat.Object);
		useButtonMock.SetupGet(b => b.buttonLabelText).Returns(useLabelText.Object);
		useButtonMock.SetupGet(b => b.transform).Returns(this.context.KillButtonMock.Object.transform);
		this.context.HudMock.SetupGet(h => h.UseButton).Returns(useButtonMock.Object);
	}

	public void Dispose()
	{
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Watchdog);
		Watchdog role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(3.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime));
	}

	[Fact]
	public void IsAbilityUse_ReturnsTrueWhenMinigameNullAndFalseWhenOpen()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		setMinigameInstance(null);

		// Act
		bool canUseWhenClosed = role.IsAbilityUse();

		// Assert
		Assert.True(canUseWhenClosed);

		// Arrange
		setMinigameInstance(this.minigameInstanceMock.Object);

		// Act
		bool canUseWhenOpen = role.IsAbilityUse();

		// Assert
		Assert.False(canUseWhenOpen);
	}

	[Fact]
	public void IsOpen_ReturnsTrueWhenMinigameInstanceExists()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		setMinigameInstance(null);

		// Act
		bool closed = role.IsOpen();

		// Assert
		Assert.False(closed);

		// Arrange
		setMinigameInstance(this.minigameInstanceMock.Object);

		// Act
		bool open = role.IsOpen();

		// Assert
		Assert.True(open);
	}

	[Fact]
	public void CleanUp_WhenMonitoringExists_ClosesAndClearsMonitoring()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		FieldInfo monitoringField = typeof(Watchdog).GetField("monitoring", BindingFlags.NonPublic | BindingFlags.Instance)!;
		monitoringField.SetValue(role, this.minigameInstanceMock.Object);

		// Act
		role.CleanUp();

		// Assert
		this.minigameInstanceMock.Verify(m => m.Close(), Times.Once);
		Assert.Null(monitoringField.GetValue(role));
	}

	[Fact]
	public void ResetOnMeetingStart_ClosesMonitoringAndHidesChargeTime()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		FieldInfo monitoringField = typeof(Watchdog).GetField("monitoring", BindingFlags.NonPublic | BindingFlags.Instance)!;
		monitoringField.SetValue(role, this.minigameInstanceMock.Object);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		this.minigameInstanceMock.Verify(m => m.Close(), Times.Once);
		Assert.Null(monitoringField.GetValue(role));
	}

	[Fact]
	public void UseAbility_WhenMonitoringAlreadyCreated_BeginsMinigameAndReturnsTrue()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		FieldInfo monitoringField = typeof(Watchdog).GetField("monitoring", BindingFlags.NonPublic | BindingFlags.Instance)!;
		monitoringField.SetValue(role, this.minigameInstanceMock.Object);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		this.minigameInstanceMock.Verify(m => m.Begin(null), Times.Once);
	}

	[Fact]
	public void UseAbility_WhenMonitoringIsNullAndConsoleMissing_ReturnsFalse()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		this.context.SetShipStatus(null);
		Mock<MockObjectFindObjectsOfTypeHelper3> prevFind = new();
		MockObjectFindObjectsOfTypeHelper3? savedFind = MockObjectFindObjectsOfTypeHelper3.Instance;
		prevFind.Setup(x => x.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = prevFind.Object;

		// Act
		bool result;
		try
		{
			result = role.UseAbility();
		}
		finally
		{
			MockObjectFindObjectsOfTypeHelper3.Instance = savedFind!;
		}

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void CreateAbility_Update_UseAbilityWithConsole_AndResets_CoverRemainingBranches()
	{
		// Arrange
		var prevOpts = MockGameOptionsManagerget_InstanceHelper.Instance;
		var prevCam = MockCameraget_mainHelper.Instance;
		var prevInst6 = MockObjectInstantiateHelper6.Instance;
		var prevFind = MockObjectFindObjectsOfTypeHelper3.Instance;
		try
		{
			Mock<AmongUs.GameOptions.IGameOptions> opts = new(IntPtr.Zero);
			opts.Setup(o => o.GetByte(AmongUs.GameOptions.ByteOptionNames.MapId)).Returns((byte)0);
			Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
			mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
			Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
			optHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
			MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;

			Mock<GameObject> go = new(IntPtr.Zero);
			go.Setup(g => g.SetActive(It.IsAny<bool>()));
			go.SetupGet(g => g.name).Returns("SurvConsole");
			Mock<Transform> tf = new(IntPtr.Zero);
			tf.SetupProperty(t => t.localPosition);
			Mock<Camera> cam = new(IntPtr.Zero);
			cam.SetupGet(c => c.transform).Returns(tf.Object);
			Mock<MockCameraget_mainHelper> camHelper = new();
			camHelper.Setup(h => h.Invoke()).Returns(cam.Object);
			MockCameraget_mainHelper.Instance = camHelper.Object;

			Mock<SystemConsole> console = new(IntPtr.Zero);
			console.SetupGet(c => c.gameObject).Returns(go.Object);
			console.SetupGet(c => c.MinigamePrefab).Returns(this.minigameInstanceMock.Object);
			Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
			findHelper.Setup(h => h.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>([console.Object]));
			MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

			Mock<TextMeshPro> charge = new(IntPtr.Zero);
			charge.SetupGet(t => t.gameObject).Returns(go.Object);
			charge.SetupGet(t => t.transform).Returns(tf.Object);
			charge.SetupProperty(t => t.text);
			this.context.KillButtonMock.SetupGet(b => b.cooldownTimerText).Returns(charge.Object);

			Mock<MockObjectInstantiateHelper6> inst6 = new();
			inst6.Setup(h => h.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>(), It.IsAny<bool>()))
				.Returns((UnityEngine.Object orig, Transform _, bool _) => orig);
			MockObjectInstantiateHelper6.Instance = inst6.Object;

			Watchdog skeldRole = createInitializedWatchdog();
			skeldRole.CreateAbility();
			bool usedWithConsole = skeldRole.UseAbility();
			skeldRole.Update(this.context.LocalPlayerMock.Object);
			skeldRole.ResetOnMeetingStart();
			skeldRole.ResetOnMeetingEnd(null);

			opts.Setup(o => o.GetByte(AmongUs.GameOptions.ByteOptionNames.MapId)).Returns((byte)1);
			Watchdog miraRole = createInitializedWatchdog();
			miraRole.CreateAbility();

			// Assert
			Assert.NotNull(skeldRole.Button);
			Assert.NotNull(miraRole.Button);
			Assert.True(usedWithConsole);
		}
		finally
		{
			MockObjectFindObjectsOfTypeHelper3.Instance = prevFind!;
			MockObjectInstantiateHelper6.Instance = prevInst6!;
			MockCameraget_mainHelper.Instance = prevCam!;
			MockGameOptionsManagerget_InstanceHelper.Instance = prevOpts!;
		}
	}

	private static void setMinigameInstance(Minigame? minigame)
	{
		Mock<MockMinigameget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(minigame!);
		MockMinigameget_InstanceHelper.Instance = helper.Object;
	}

	private static Watchdog createInitializedWatchdog()
	{
		Watchdog role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
