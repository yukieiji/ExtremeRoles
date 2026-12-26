using System;
using System.Collections.Generic;
using System.Reflection;

using MonoMod.RuntimeDetour;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ScannerRoleTests : IDisposable
{
	private delegate bool TryGetPlayerRoomOrig(PlayerControl player, out SystemTypes? roomId);
	private delegate bool TryGetPlayerRoomHook(TryGetPlayerRoomOrig orig, PlayerControl player, out SystemTypes? roomId);

	private static readonly FieldInfo selectedRoomField = typeof(ScannerRole)
		.GetField("selectedRoom", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo isScanningField = typeof(ScannerRole)
		.GetField("isScanning", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo prevPlayerPosField = typeof(ScannerRole)
		.GetField("prevPlayerPos", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo abilityTextField = typeof(ScannerRole)
		.GetField("abilityText", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo selectRoomMethod = typeof(ScannerRole)
		.GetMethod("selectRoom", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo isUseMethod = typeof(ScannerRole)
		.GetMethod("isUse", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo tryGetPlayerRoomMethod = typeof(Player)
		.GetMethod(nameof(Player.TryGetPlayerRoom), BindingFlags.Public | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly MockLayerMaskop_ImplicitHelper2? prevLayerMaskHelper;
	private readonly MockObjectDestroyHelper2? prevDestroyHelper;
	private readonly Mock<MockObjectDestroyHelper2> destroyHelperMock;
	private readonly MockMeetingHudget_InstanceHelper? prevMeetingHelper;
	private readonly MockPlayerCustomizationMenuget_InstanceHelper? prevCustomizationHelper;
	private readonly MockExileControllerget_InstanceHelper? prevExileHelper;
	private readonly MockIntroCutsceneget_InstanceHelper? prevIntroHelper;
	private readonly MockMapBehaviourget_InstanceHelper? prevMapHelper;

	public ScannerRoleTests()
	{
		this.prevLayerMaskHelper = MockLayerMaskop_ImplicitHelper2.Instance;
		this.prevDestroyHelper = MockObjectDestroyHelper2.Instance;
		this.prevMeetingHelper = MockMeetingHudget_InstanceHelper.Instance;
		this.prevCustomizationHelper = MockPlayerCustomizationMenuget_InstanceHelper.Instance;
		this.prevExileHelper = MockExileControllerget_InstanceHelper.Instance;
		this.prevIntroHelper = MockIntroCutsceneget_InstanceHelper.Instance;
		this.prevMapHelper = MockMapBehaviourget_InstanceHelper.Instance;

		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Scanner);

			Mock<MockLayerMaskop_ImplicitHelper2> lmHelper = new();
			lmHelper.Setup(h => h.Invoke(It.IsAny<int>())).Returns(default(LayerMask));
			MockLayerMaskop_ImplicitHelper2.Instance = lmHelper.Object;

			this.destroyHelperMock = new Mock<MockObjectDestroyHelper2>();
			this.destroyHelperMock.Setup(d => d.Invoke(It.IsAny<UnityEngine.Object>()));
			MockObjectDestroyHelper2.Instance = this.destroyHelperMock.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockMapBehaviourget_InstanceHelper.Instance = this.prevMapHelper!;
		MockIntroCutsceneget_InstanceHelper.Instance = this.prevIntroHelper!;
		MockExileControllerget_InstanceHelper.Instance = this.prevExileHelper!;
		MockPlayerCustomizationMenuget_InstanceHelper.Instance = this.prevCustomizationHelper!;
		MockMeetingHudget_InstanceHelper.Instance = this.prevMeetingHelper!;
		MockObjectDestroyHelper2.Instance = this.prevDestroyHelper!;
		MockLayerMaskop_ImplicitHelper2.Instance = this.prevLayerMaskHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateAbility_CreatesChargingAndActivatingCountBehaviourWithMaxChargeTime()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();

		// Act
		scanner.CreateAbility();

		// Assert
		Assert.NotNull(scanner.Button);
		ChargingAndActivatingCountBehaviour behaviour = Assert.IsType<ChargingAndActivatingCountBehaviour>(
			scanner.Button!.Behavior);
		Assert.Equal(float.MaxValue, behaviour.ChargeTime);
	}

	[Fact]
	public void BehaviorIsUse_WhenNotScanningAndHasCount_ReturnsTrue()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();

		// Act
		bool canUse = scanner.Button!.Behavior.IsUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void BehaviorIsUse_WhenCannotMove_ReturnsFalse()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		bool canUse = scanner.Button!.Behavior.IsUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void BehaviorIsUse_WhenAbilityCountZero_ReturnsFalse()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		behaviour.SetAbilityCount(0);

		// Act
		bool canUse = behaviour.IsUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void BehaviorIsUse_AfterMeetingCycle_ReturnsTrue()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Cafeteria, new Vector2(1.0f, 1.0f));
		scanner.Button.OnMeetingStart();
		scanner.ResetOnMeetingStart();
		scanner.Button.OnMeetingEnd();
		scanner.ResetOnMeetingEnd();

		// Act
		bool canUse = behaviour.IsUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsUse_WhenChargingAndNoUIOpen_ReturnsTrue()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		setupMinigameUseMocks(meetingHud: null);

		// Act
		bool canUse = (bool)isUseMethod.Invoke(scanner, [true, 0.0f])!;

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsUse_WhenChargingAndMeetingOpen_ReturnsFalse()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		Mock<MeetingHud> meetingMock = new(IntPtr.Zero);
		setupMinigameUseMocks(meetingHud: meetingMock.Object);

		// Act
		bool canUse = (bool)isUseMethod.Invoke(scanner, [true, 0.0f])!;

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void TryUseAbility_WhenChargingAndNoRoomSelected_ReturnsFalse()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;

		// Act
		bool used = behaviour.TryUseAbility(0.0f, AbilityState.Charging, out AbilityState newState);

		// Assert
		Assert.False(used);
		Assert.Equal(AbilityState.Charging, newState);
		Assert.False(behaviour.CanAbilityActiving);
		Assert.False((bool)isScanningField.GetValue(scanner)!);
	}

	[Fact]
	public void TryUseAbility_WhenChargingAndRoomSelected_TransitionsToActivatingWithoutReducingCount()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		int initialCount = behaviour.AbilityCount;
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 2.0f));
		selectRoomWithoutButtonClick(scanner, SystemTypes.Cafeteria);

		// Act
		bool used = behaviour.TryUseAbility(0.0f, AbilityState.Charging, out AbilityState newState);

		// Assert
		Assert.True(used);
		Assert.Equal(AbilityState.Activating, newState);
		Assert.Equal(initialCount, behaviour.AbilityCount);
		Assert.True(behaviour.CanAbilityActiving);
		Assert.True((bool)isScanningField.GetValue(scanner)!);
		Assert.Equal(new Vector2(1.0f, 2.0f), (Vector2)prevPlayerPosField.GetValue(scanner)!);
	}

	[Fact]
	public void TryUseAbility_WhenActivating_ReturnsFalse()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Cafeteria, new Vector2(1.0f, 2.0f));

		// Act
		bool used = behaviour.TryUseAbility(0.0f, AbilityState.Activating, out AbilityState newState);

		// Assert
		Assert.False(used);
		Assert.Equal(AbilityState.Activating, newState);
	}

	[Fact]
	public void SelectRoom_SetsSelectedRoomAndInvokesButtonClick()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();

		bool clicked = false;
		Mock<UnityEngine.UI.Button.ButtonClickedEvent> onClickMock = new(IntPtr.Zero);
		onClickMock.Setup(e => e.Invoke()).Callback(() => clicked = true);
		Mock<PassiveButton> passiveMock = new(IntPtr.Zero);
		passiveMock.SetupGet(p => p.OnClick).Returns(onClickMock.Object);
		Mock<Transform> tfMock = Mock<Transform>.Get(scanner.Button!.Transform);
		tfMock.Setup(t => t.TryGetComponent<PassiveButton>(out It.Ref<PassiveButton>.IsAny))
			.Returns((out PassiveButton btn) =>
			{
				btn = passiveMock.Object;
				return true;
			});

		// Act
		selectRoomMethod.Invoke(scanner, [SystemTypes.Cafeteria]);

		// Assert
		Assert.Equal(SystemTypes.Cafeteria, (SystemTypes?)selectedRoomField.GetValue(scanner));
		Assert.True(clicked);
	}

	[Fact]
	public void Update_WhenNotScanning_HidesAbilityText()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		List<bool> activeCalls = [];
		setupTrackedAbilityText(scanner, activeCalls);

		// Act
		scanner.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal([false], activeCalls);
	}

	[Fact]
	public void Update_WhenScanningAndStandingStill_ShowsScanningText()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		List<bool> activeCalls = [];
		TextMeshPro abilityText = setupTrackedAbilityText(scanner, activeCalls);
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Cafeteria, new Vector2(1.0f, 1.0f));
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 1.0f));

		// Act
		scanner.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal("scanningText", abilityText.text);
		Assert.Equal([true], activeCalls);
	}

	[Fact]
	public void Update_WhenScanningAndPlayerMoves_ClearsStateDisablesCanAbilityActivingAndHidesText()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		int initialCount = behaviour.AbilityCount;
		List<bool> activeCalls = [];
		setupTrackedAbilityText(scanner, activeCalls);
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Cafeteria, new Vector2(0.0f, 0.0f));
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(5.0f, 0.0f));

		// Act
		scanner.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.False(behaviour.CanAbilityActiving);
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.Equal(initialCount, behaviour.AbilityCount);
		Assert.Equal([false], activeCalls);
	}

	[Fact]
	public void AbilityOff_WhenScanningAndRoomEmpty_ReducesCountClearsStateAndShowsEmptyPopUp()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		int initialCount = behaviour.AbilityCount;
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Cafeteria, new Vector2(0.0f, 0.0f));
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = null;
				return false;
			}));

		// Act
		behaviour.AbilityOff();

		// Assert
		Assert.Equal(initialCount - 1, behaviour.AbilityCount);
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.False(behaviour.CanAbilityActiving);
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.Contains("scanResultEmpty", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void AbilityOff_WhenScanningAndPlayerInRoom_ReducesCountClearsStateAndShowsFoundPopUp()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		int initialCount = behaviour.AbilityCount;
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Cafeteria, new Vector2(0.0f, 0.0f));
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = SystemTypes.Cafeteria;
				return true;
			}));

		// Act
		behaviour.AbilityOff();

		// Assert
		Assert.Equal(initialCount - 1, behaviour.AbilityCount);
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.False(behaviour.CanAbilityActiving);
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.Contains("scanResultFound", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void ForceAbilityOff_WhenScanning_DoesNotReduceCountOrShowPopUpAndClearsState()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		int initialCount = behaviour.AbilityCount;
		List<bool> activeCalls = [];
		setupTrackedAbilityText(scanner, activeCalls);
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Cafeteria, new Vector2(0.0f, 0.0f));
		this.context.PopUpBodyMock.Object.text = string.Empty;
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = SystemTypes.Cafeteria;
				return true;
			}));

		// Act
		behaviour.ForceAbilityOff();

		// Assert
		Assert.Equal(initialCount, behaviour.AbilityCount);
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.False(behaviour.CanAbilityActiving);
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.Equal([false], activeCalls);
		Assert.Equal(string.Empty, this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenScanning_ClearsStateWithoutShowingPopUpAndClearsExistingPopUp()
	{
		// Arrange
		ScannerRole scanner = createInitializedScanner();
		scanner.CreateAbility();
		ChargingAndActivatingCountBehaviour behaviour = (ChargingAndActivatingCountBehaviour)scanner.Button!.Behavior;
		int initialCount = behaviour.AbilityCount;
		List<bool> activeCalls = [];
		setupTrackedAbilityText(scanner, activeCalls);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = null;
				return false;
			}));
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Electrical, new Vector2(0.0f, 0.0f));
		behaviour.AbilityOff();
		this.context.PopUpBodyMock.Object.text = string.Empty;
		activeCalls.Clear();
		this.destroyHelperMock.Invocations.Clear();
		startScanningViaBehavior(scanner, behaviour, SystemTypes.Electrical, new Vector2(0.0f, 0.0f));

		// Act
		scanner.Button.OnMeetingStart();
		scanner.ResetOnMeetingStart();

		// Assert
		Assert.Equal(initialCount - 1, behaviour.AbilityCount);
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.False(behaviour.CanAbilityActiving);
		Assert.Contains(false, activeCalls);
		Assert.Equal(string.Empty, this.context.PopUpBodyMock.Object.text);
		this.destroyHelperMock.Verify(d => d.Invoke(It.IsAny<UnityEngine.Object>()), Times.AtLeastOnce);
	}

	private static ScannerRole createInitializedScanner()
	{
		ScannerRole scanner = new();
		scanner.CreateRoleAllOption();
		scanner.Initialize();
		return scanner;
	}

	private void startScanningViaBehavior(
		ScannerRole scanner,
		ChargingAndActivatingCountBehaviour behaviour,
		SystemTypes room,
		Vector2 position)
	{
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(position);
		selectRoomWithoutButtonClick(scanner, room);
		bool started = behaviour.TryUseAbility(0.0f, AbilityState.Charging, out _);
		if (!started)
		{
			throw new InvalidOperationException("Failed to start scanning via behaviour.");
		}
	}

	private static void selectRoomWithoutButtonClick(ScannerRole scanner, SystemTypes room)
	{
		Mock<UnityEngine.UI.Button.ButtonClickedEvent> onClickMock = new(IntPtr.Zero);
		onClickMock.Setup(e => e.Invoke());
		Mock<PassiveButton> passiveMock = new(IntPtr.Zero);
		passiveMock.SetupGet(p => p.OnClick).Returns(onClickMock.Object);
		Mock<Transform> tfMock = Mock<Transform>.Get(scanner.Button!.Transform);
		tfMock.Setup(t => t.TryGetComponent<PassiveButton>(out It.Ref<PassiveButton>.IsAny))
			.Returns((out PassiveButton btn) =>
			{
				btn = passiveMock.Object;
				return true;
			});
		selectRoomMethod.Invoke(scanner, [room]);
	}

	private void setupMinigameUseMocks(MeetingHud? meetingHud)
	{
		Mock<PlayerPhysics> physicsMock = new(IntPtr.Zero);
		physicsMock.SetupGet(p => p.DoingCustomAnimation).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.inVent).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.shapeshifting).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.waitingForShapeshiftResponse).Returns(false);
		this.context.LocalPlayerMock.SetupGet(p => p.MyPhysics).Returns(physicsMock.Object);

		Mock<ChatController> chatMock = new(IntPtr.Zero);
		chatMock.SetupGet(c => c.IsOpenOrOpening).Returns(false);
		Mock<KillOverlay> killOverlayMock = new(IntPtr.Zero);
		killOverlayMock.SetupGet(k => k.IsOpen).Returns(false);
		Mock<OptionsMenuBehaviour> gameMenuMock = new(IntPtr.Zero);
		gameMenuMock.SetupGet(g => g.IsOpen).Returns(false);

		this.context.HudMock.SetupGet(h => h.Chat).Returns(chatMock.Object);
		this.context.HudMock.SetupGet(h => h.KillOverlay).Returns(killOverlayMock.Object);
		this.context.HudMock.SetupGet(h => h.GameMenu).Returns(gameMenuMock.Object);
		this.context.HudMock.SetupGet(h => h.IsIntroDisplayed).Returns(false);

		Mock<MockMeetingHudget_InstanceHelper> meetingHelper = new();
		meetingHelper.Setup(x => x.Invoke()).Returns(meetingHud!);
		MockMeetingHudget_InstanceHelper.Instance = meetingHelper.Object;

		Mock<MockPlayerCustomizationMenuget_InstanceHelper> customizationHelper = new();
		customizationHelper.Setup(x => x.Invoke()).Returns((PlayerCustomizationMenu)null!);
		MockPlayerCustomizationMenuget_InstanceHelper.Instance = customizationHelper.Object;

		Mock<MockExileControllerget_InstanceHelper> exileHelper = new();
		exileHelper.Setup(x => x.Invoke()).Returns((ExileController)null!);
		MockExileControllerget_InstanceHelper.Instance = exileHelper.Object;

		Mock<MockIntroCutsceneget_InstanceHelper> introHelper = new();
		introHelper.Setup(x => x.Invoke()).Returns((IntroCutscene)null!);
		MockIntroCutsceneget_InstanceHelper.Instance = introHelper.Object;

		Mock<MockMapBehaviourget_InstanceHelper> mapHelper = new();
		mapHelper.Setup(x => x.Invoke()).Returns((MapBehaviour)null!);
		MockMapBehaviourget_InstanceHelper.Instance = mapHelper.Object;
	}

	private static TextMeshPro setupTrackedAbilityText(ScannerRole scanner, List<bool> activeCalls)
	{
		Mock<GameObject> goMock = new(IntPtr.Zero);
		goMock.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool active) => activeCalls.Add(active));
		Mock<TextMeshPro> textMock = new(IntPtr.Zero);
		textMock.SetupGet(t => t.gameObject).Returns(goMock.Object);
		textMock.SetupProperty(t => t.text);
		textMock.SetupProperty(t => t.color);
		abilityTextField.SetValue(scanner, textMock.Object);
		return textMock.Object;
	}
}
