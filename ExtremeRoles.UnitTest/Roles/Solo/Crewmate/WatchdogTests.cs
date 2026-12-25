using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class WatchdogTests : IDisposable
{
	private static readonly FieldInfo monitoringField = typeof(Watchdog)
		.GetField("monitoring", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo chargeTimeField = typeof(Watchdog)
		.GetField("chargeTime", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly Mock<Minigame> minigameInstanceMock;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindHelper;
	private readonly Mock<Sprite> camSpriteMock;
	private readonly Mock<Sprite> doorLogSpriteMock;
	private readonly Mock<IGameOptions> gameOptionsMock;

	public WatchdogTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.previousFindHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		try
		{
			setMinigameInstance(null);

			this.gameOptionsMock = new Mock<IGameOptions>(IntPtr.Zero);
			this.gameOptionsMock.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns((byte)0);
			Mock<GameOptionsManager> mgrMock = new(IntPtr.Zero);
			mgrMock.SetupGet(m => m.CurrentGameOptions).Returns(this.gameOptionsMock.Object);
			Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
			optHelper.Setup(h => h.Invoke()).Returns(mgrMock.Object);
			MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;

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
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindHelper!;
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
	public void CreateAbility_WhenMapIsSkeld_UsesSecurityCameraSprite()
	{
		// Arrange
		this.gameOptionsMock.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns((byte)0);
		Watchdog role = createInitializedWatchdog();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.Same(this.camSpriteMock.Object, role.Button!.Behavior.Graphic.Img);
	}

	[Fact]
	public void CreateAbility_WhenMapIsMira_UsesDoorLogSprite()
	{
		// Arrange
		this.gameOptionsMock.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns((byte)1);
		Watchdog role = createInitializedWatchdog();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.Same(this.doorLogSpriteMock.Object, role.Button!.Behavior.Graphic.Img);
	}

	[Fact]
	public void IsAbilityUse_WhenMinigameNull_ReturnsTrue()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		setMinigameInstance(null);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenMinigameOpen_ReturnsFalse()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		setMinigameInstance(this.minigameInstanceMock.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsOpen_WhenMinigameNull_ReturnsFalse()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		setMinigameInstance(null);

		// Act
		bool open = role.IsOpen();

		// Assert
		Assert.False(open);
	}

	[Fact]
	public void IsOpen_WhenMinigameExists_ReturnsTrue()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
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
		monitoringField.SetValue(role, this.minigameInstanceMock.Object);
		List<bool> activeCalls = [];
		setupTrackedChargeTime(role, activeCalls);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		this.minigameInstanceMock.Verify(m => m.Close(), Times.Once);
		Assert.Null(monitoringField.GetValue(role));
		Assert.Equal([false], activeCalls);
	}

	[Fact]
	public void Update_WhenAbilityInactive_CreatesChargeTimeAndHidesIt()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		role.CreateAbility();
		List<bool> activeCalls = [];
		Mock<GameObject> goMock = new(IntPtr.Zero);
		goMock.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool active) => activeCalls.Add(active));
		Mock<Transform> tfMock = new(IntPtr.Zero);
		tfMock.SetupProperty(t => t.localPosition);
		Mock<TextMeshPro> chargeMock = new(IntPtr.Zero);
		chargeMock.SetupGet(t => t.gameObject).Returns(goMock.Object);
		chargeMock.SetupGet(t => t.transform).Returns(tfMock.Object);
		this.context.KillButtonMock.SetupGet(b => b.cooldownTimerText).Returns(chargeMock.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.NotNull(chargeTimeField.GetValue(role));
		Assert.Equal([false], activeCalls);
	}

	[Fact]
	public void UseAbility_WhenMonitoringAlreadyCreated_BeginsMinigameAndReturnsTrue()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		monitoringField.SetValue(role, this.minigameInstanceMock.Object);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		this.minigameInstanceMock.Verify(m => m.Begin(null), Times.Once);
	}

	[Fact]
	public void UseAbility_WhenMonitoringIsNullAndConsoleExists_InstantiatesAndBeginsMinigame()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		Mock<GameObject> go = new(IntPtr.Zero);
		go.SetupGet(g => g.name).Returns("SurvConsole");
		Mock<SystemConsole> console = new(IntPtr.Zero);
		console.SetupGet(c => c.gameObject).Returns(go.Object);
		console.SetupGet(c => c.MinigamePrefab).Returns(this.minigameInstanceMock.Object);
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(h => h.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>([console.Object]));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Same(this.minigameInstanceMock.Object, monitoringField.GetValue(role));
		this.minigameInstanceMock.Verify(m => m.Begin(null), Times.Once);
	}

	[Fact]
	public void UseAbility_WhenMonitoringIsNullAndConsoleMissing_ReturnsFalse()
	{
		// Arrange
		Watchdog role = createInitializedWatchdog();
		this.context.SetShipStatus(null);
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	private static void setupTrackedChargeTime(Watchdog role, List<bool> activeCalls)
	{
		Mock<GameObject> goMock = new(IntPtr.Zero);
		goMock.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool active) => activeCalls.Add(active));
		Mock<TextMeshPro> textMock = new(IntPtr.Zero);
		textMock.SetupGet(t => t.gameObject).Returns(goMock.Object);
		textMock.SetupProperty(t => t.text);
		chargeTimeField.SetValue(role, textMock.Object);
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
