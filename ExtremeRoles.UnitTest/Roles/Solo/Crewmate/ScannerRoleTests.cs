using System;
using System.Collections.Generic;
using System.Reflection;

using MonoMod.RuntimeDetour;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability.Behavior.Interface;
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

	private static readonly MethodInfo reposeMethod = typeof(ScannerRole)
		.GetMethod("repose", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo tryGetPlayerRoomMethod = typeof(Player)
		.GetMethod(nameof(Player.TryGetPlayerRoom), BindingFlags.Public | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly MockLayerMaskop_ImplicitHelper2? prevLayerMaskHelper;
	private readonly MockObjectDestroyHelper2? prevDestroyHelper;
	private readonly Mock<MockObjectDestroyHelper2> destroyHelperMock;

	public ScannerRoleTests()
	{
		this.prevLayerMaskHelper = MockLayerMaskop_ImplicitHelper2.Instance;
		this.prevDestroyHelper = MockObjectDestroyHelper2.Instance;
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
		MockObjectDestroyHelper2.Instance = this.prevDestroyHelper!;
		MockLayerMaskop_ImplicitHelper2.Instance = this.prevLayerMaskHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		var scanner = createInitializedScanner();

		// Act
		scanner.CreateAbility();

		// Assert
		Assert.NotNull(scanner.Button);
	}

	[Fact]
	public void BehaviorIsUse_WhenNotScanningAndReady_ReturnsTrue()
	{
		// Arrange
		var scanner = createInitializedScanner();
		scanner.CreateAbility();

		// Act
		bool canUse = scanner.Button!.Behavior.IsUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void BehaviorIsUse_AfterMeetingCycle_ReturnsTrue()
	{
		// Arrange
		var scanner = createInitializedScanner();
		scanner.CreateAbility();
		scanner.Button!.OnMeetingStart();
		scanner.ResetOnMeetingStart();
		scanner.Button.OnMeetingEnd();
		scanner.ResetOnMeetingEnd();

		// Act
		bool canUse = scanner.Button.Behavior.IsUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void CanAbilityActiving_WhenNotScanning_ReturnsFalse()
	{
		// Arrange
		var scanner = createInitializedScanner();
		scanner.CreateAbility();
		var activating = Assert.IsAssignableFrom<IActivatingBehavior>(scanner.Button!.Behavior);

		// Act
		bool canActiving = activating.CanAbilityActiving;

		// Assert
		Assert.False(canActiving);
	}

	[Fact]
	public void CanAbilityActiving_WhenScanning_ReturnsTrue()
	{
		// Arrange
		var scanner = createInitializedScanner();
		scanner.CreateAbility();
		var activating = Assert.IsAssignableFrom<IActivatingBehavior>(scanner.Button!.Behavior);
		isScanningField.SetValue(scanner, true);

		// Act
		bool canActiving = activating.CanAbilityActiving;

		// Assert
		Assert.True(canActiving);
	}

	[Fact]
	public void IsAbilityUse_WhenInCommonUseState_ReturnsTrue()
	{
		// Arrange
		var scanner = createInitializedScanner();

		// Act
		bool canUse = scanner.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenNoRoomSelected_ReturnsFalseAndScanningIsFalse()
	{
		// Arrange
		var scanner = createInitializedScanner();

		// Act
		bool useResult = scanner.UseAbility();

		// Assert
		Assert.False(useResult);
		Assert.False((bool)isScanningField.GetValue(scanner)!);
	}

	[Fact]
	public void UseAbility_WhenRoomSelected_ReturnsTrueAndSetsIsScanningTrue()
	{
		// Arrange
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 2.0f));
		var scanner = createInitializedScanner();
		selectedRoomField.SetValue(scanner, SystemTypes.Cafeteria);

		// Act
		bool useResult = scanner.UseAbility();

		// Assert
		Assert.True(useResult);
		Assert.True((bool)isScanningField.GetValue(scanner)!);
		Assert.Equal(new Vector2(1.0f, 2.0f), (Vector2)prevPlayerPosField.GetValue(scanner)!);
	}

	[Fact]
	public void SelectRoom_SetsSelectedRoomAndInvokesButtonClick()
	{
		// Arrange
		var scanner = createInitializedScanner();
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
		var scanner = createInitializedScanner();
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
		var scanner = createInitializedScanner();
		List<bool> activeCalls = [];
		TextMeshPro abilityText = setupTrackedAbilityText(scanner, activeCalls);
		isScanningField.SetValue(scanner, true);
		prevPlayerPosField.SetValue(scanner, new Vector2(1f, 1f));
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1f, 1f));

		// Act
		scanner.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal("scanningText", abilityText.text);
		Assert.Equal([true], activeCalls);
	}

	[Fact]
	public void Update_WhenScanningAndPlayerMoves_CancelsScanAndHidesText()
	{
		// Arrange
		var scanner = createInitializedScanner();
		List<bool> activeCalls = [];
		setupTrackedAbilityText(scanner, activeCalls);
		isScanningField.SetValue(scanner, true);
		selectedRoomField.SetValue(scanner, SystemTypes.Cafeteria);
		prevPlayerPosField.SetValue(scanner, new Vector2(0f, 0f));
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(5f, 0f));

		// Act
		scanner.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.Equal([false], activeCalls);
	}

	[Fact]
	public void Repose_WhenRoomEmpty_ShowsScanResultEmptyPopUp()
	{
		// Arrange
		var scanner = createInitializedScanner();
		isScanningField.SetValue(scanner, true);
		selectedRoomField.SetValue(scanner, SystemTypes.Cafeteria);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = null;
				return false;
			}));

		// Act
		reposeMethod.Invoke(scanner, null);

		// Assert
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.Contains("scanResultEmpty", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void Repose_WhenPlayerInRoom_ShowsScanResultFoundPopUp()
	{
		// Arrange
		var scanner = createInitializedScanner();
		isScanningField.SetValue(scanner, true);
		selectedRoomField.SetValue(scanner, SystemTypes.Cafeteria);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = SystemTypes.Cafeteria;
				return true;
			}));

		// Act
		reposeMethod.Invoke(scanner, null);

		// Assert
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.Contains("scanResultFound", this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void ResetOnMeetingStart_ResetsScanningSelectedRoomHidesTextAndClearsPopUp()
	{
		// Arrange
		var scanner = createInitializedScanner();
		List<bool> activeCalls = [];
		setupTrackedAbilityText(scanner, activeCalls);
		selectedRoomField.SetValue(scanner, SystemTypes.Electrical);
		isScanningField.SetValue(scanner, true);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		using Hook roomHook = new(
			tryGetPlayerRoomMethod,
			new TryGetPlayerRoomHook((_, _, out roomId) =>
			{
				roomId = null;
				return false;
			}));
		reposeMethod.Invoke(scanner, null);
		selectedRoomField.SetValue(scanner, SystemTypes.Electrical);
		isScanningField.SetValue(scanner, true);
		activeCalls.Clear();
		this.destroyHelperMock.Invocations.Clear();

		// Act
		scanner.ResetOnMeetingStart();

		// Assert
		Assert.Null(selectedRoomField.GetValue(scanner));
		Assert.False((bool)isScanningField.GetValue(scanner)!);
		Assert.Equal([false], activeCalls);
		this.destroyHelperMock.Verify(d => d.Invoke(It.IsAny<UnityEngine.Object>()), Times.AtLeastOnce);
	}

	private static ScannerRole createInitializedScanner()
	{
		var scanner = new ScannerRole();
		scanner.CreateRoleAllOption();
		scanner.Initialize();
		return scanner;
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
