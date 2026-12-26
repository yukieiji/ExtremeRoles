using System;
using System.Collections.Generic;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using Moq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using Xunit;

using ExtremeRoles.Extension.Manager;
using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.CustomOption.Interfaces;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class OpenerTests : IDisposable
{
	private static readonly FieldInfo systemManagerInstanceField = typeof(ExtremeSystemTypeManager)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo cachedArrangeField = typeof(HudManagerExtension)
		.GetField("cachedArrange", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo spriteCacheField = typeof(LruCache<string, Sprite>)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly MockPlayerControlget_LocalPlayerHelper? previousLocalPlayerHelper;
	private readonly MockAmongUsClientget_InstanceHelper? previousClientHelper;
	private readonly MockLobbyBehaviourget_InstanceHelper? previousLobbyHelper;
	private readonly MockDestroyableSingletonget_InstanceHelper<HudManager>? previousHudHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<HudManager>? previousHudExistsHelper;
	private readonly MockDestroyableSingletonget_InstanceHelper<TranslationController>? previousTranslationHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>? previousTranslationExistsHelper;
	private readonly MockShipStatusget_InstanceHelper? previousShipStatusHelper;
	private readonly MockMeetingHudget_InstanceHelper? previousMeetingHudHelper;
	private readonly MockExileControllerget_InstanceHelper? previousExileControllerHelper;
	private readonly MockObjectInstantiateHelper? previousInstantiateHelper;
	private readonly MockObjectInstantiateHelper5? previousInstantiate5Helper;
	private readonly MockObjectInstantiateHelper6? previousInstantiate6Helper;
	private readonly MockObjectInstantiateHelper7? previousInstantiate7Helper;
	private readonly MockObjectInstantiateHelper10? previousInstantiate10Helper;
	private readonly MockObjectInstantiateHelper11? previousInstantiate11Helper;
	private readonly MockUnityActionop_ImplicitHelper? previousUnityActionImplicitHelper;
	private readonly MockVector3get_oneHelper? previousVector3OneHelper;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsManagerHelper;
	private readonly IExtremeSystemTypeManager? previousSystemManager;
	private readonly object? previousCachedArrange;
	private readonly object? previousSpriteCache;

	private readonly Mock<PlayerControl> localPlayerMock;
	private readonly Mock<NetworkedPlayerInfo> localPlayerInfoMock;
	private readonly Mock<Transform> localPlayerTransformMock;
	private readonly Mock<TextMeshPro> buttonLabelTextMock;
	private readonly Mock<Material> crewmateLabelMaterialMock;
	private readonly List<(IOption option, int selection)> savedOptionSelections = [];

	public OpenerTests()
	{
		this.previousLocalPlayerHelper = MockPlayerControlget_LocalPlayerHelper.Instance;
		this.previousClientHelper = MockAmongUsClientget_InstanceHelper.Instance;
		this.previousLobbyHelper = MockLobbyBehaviourget_InstanceHelper.Instance;
		this.previousHudHelper = MockDestroyableSingletonget_InstanceHelper<HudManager>.Instance;
		this.previousHudExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<HudManager>.Instance;
		this.previousTranslationHelper = MockDestroyableSingletonget_InstanceHelper<TranslationController>.Instance;
		this.previousTranslationExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>.Instance;
		this.previousShipStatusHelper = MockShipStatusget_InstanceHelper.Instance;
		this.previousMeetingHudHelper = MockMeetingHudget_InstanceHelper.Instance;
		this.previousExileControllerHelper = MockExileControllerget_InstanceHelper.Instance;
		this.previousInstantiateHelper = MockObjectInstantiateHelper.Instance;
		this.previousInstantiate5Helper = MockObjectInstantiateHelper5.Instance;
		this.previousInstantiate6Helper = MockObjectInstantiateHelper6.Instance;
		this.previousInstantiate7Helper = MockObjectInstantiateHelper7.Instance;
		this.previousInstantiate10Helper = MockObjectInstantiateHelper10.Instance;
		this.previousInstantiate11Helper = MockObjectInstantiateHelper11.Instance;
		this.previousUnityActionImplicitHelper = MockUnityActionop_ImplicitHelper.Instance;
		this.previousVector3OneHelper = MockVector3get_oneHelper.Instance;
		this.previousGameOptionsManagerHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousSystemManager = systemManagerInstanceField.GetValue(null) as IExtremeSystemTypeManager;
		this.previousCachedArrange = cachedArrangeField.GetValue(null);
		this.previousSpriteCache = spriteCacheField.GetValue(null);

		try
		{
			MockSetupHelper.SetupUnityCommonMocks();
			MockSetupHelper.SetupObjectImplicitHelpers();
			MockSetupHelper.SetupExtremeSystemTypeManagerMock();

			Mock<MockVector3get_oneHelper> mockOne = new();
			mockOne.Setup(x => x.Invoke()).Returns(new Vector3(1f, 1f, 1f));
			MockVector3get_oneHelper.Instance = mockOne.Object;

			ExtremeRolesPlugin plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
			MockSetupHelper.SetupMockConfig(plugin);

			MockPlayerControlget_LocalPlayerHelper.Instance = null!;
			this.localPlayerMock = MockSetupHelper.SetupPlayerControlMocks();
			this.localPlayerInfoMock = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
			this.localPlayerInfoMock.SetupGet(d => d.PlayerId).Returns((byte)1);
			this.localPlayerInfoMock.SetupGet(d => d.IsDead).Returns(false);
			this.localPlayerInfoMock.SetupGet(d => d.Disconnected).Returns(false);
			this.localPlayerInfoMock.SetupGet(d => d.Object).Returns(this.localPlayerMock.Object);
			this.localPlayerTransformMock = new Mock<Transform>(IntPtr.Zero);
			this.localPlayerTransformMock.SetupGet(t => t.position).Returns(new Vector3(0f, 0f, 0f));
			this.localPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)1);
			this.localPlayerMock.SetupGet(p => p.CanMove).Returns(true);
			this.localPlayerMock.SetupGet(p => p.Data).Returns(this.localPlayerInfoMock.Object);
			this.localPlayerMock.SetupGet(p => p.transform).Returns(this.localPlayerTransformMock.Object);

			MockSetupHelper.SetupGameOptionsManagerMock();
			MockSetupHelper.SetupOptionManager();

			Mock<AmongUsClient> clientMock = MockSetupHelper.SetupAmongUsClientMock();
			clientMock.SetupGet(c => c.GameState).Returns(InnerNetClient.GameStates.Started);

			Mock<MockLobbyBehaviourget_InstanceHelper> mockLobbyHelper = new();
			mockLobbyHelper.Setup(x => x.Invoke()).Returns((LobbyBehaviour)null!);
			MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;

			Mock<TranslationController> mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
			mockTranslation
				.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
				.Returns((string id, string defaultStr, Il2CppSystem.Object[] _) => !string.IsNullOrEmpty(defaultStr) ? defaultStr : id);

			(this.buttonLabelTextMock, this.crewmateLabelMaterialMock) = setupHudManagerMock();

			spriteCacheField.SetValue(null, null);
			Mock<Sprite> spriteMock = new(IntPtr.Zero);
			LruCache<string, Sprite>.Add($"{ObjectPath.OpenerOpenDoor}115", spriteMock.Object);

			setShipStatus(null);
			setMeetingHud(null);
			setExileController(null);
			setProgressState(GameProgressSystem.Progress.Task);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		for (int i = this.savedOptionSelections.Count - 1; i >= 0; i--)
		{
			var (option, selection) = this.savedOptionSelections[i];
			option.Selection = selection;
		}
		this.savedOptionSelections.Clear();

		systemManagerInstanceField.SetValue(null, this.previousSystemManager);
		cachedArrangeField.SetValue(null, this.previousCachedArrange);
		spriteCacheField.SetValue(null, this.previousSpriteCache);

		MockPlayerControlget_LocalPlayerHelper.Instance = this.previousLocalPlayerHelper!;
		MockAmongUsClientget_InstanceHelper.Instance = this.previousClientHelper!;
		MockLobbyBehaviourget_InstanceHelper.Instance = this.previousLobbyHelper!;
		MockDestroyableSingletonget_InstanceHelper<HudManager>.Instance = this.previousHudHelper!;
		MockDestroyableSingletonget_InstanceExistsHelper<HudManager>.Instance = this.previousHudExistsHelper!;
		MockDestroyableSingletonget_InstanceHelper<TranslationController>.Instance = this.previousTranslationHelper!;
		MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>.Instance = this.previousTranslationExistsHelper!;
		MockShipStatusget_InstanceHelper.Instance = this.previousShipStatusHelper!;
		MockMeetingHudget_InstanceHelper.Instance = this.previousMeetingHudHelper!;
		MockExileControllerget_InstanceHelper.Instance = this.previousExileControllerHelper!;
		MockObjectInstantiateHelper.Instance = this.previousInstantiateHelper!;
		MockObjectInstantiateHelper5.Instance = this.previousInstantiate5Helper!;
		MockObjectInstantiateHelper6.Instance = this.previousInstantiate6Helper!;
		MockObjectInstantiateHelper7.Instance = this.previousInstantiate7Helper!;
		MockObjectInstantiateHelper10.Instance = this.previousInstantiate10Helper!;
		MockObjectInstantiateHelper11.Instance = this.previousInstantiate11Helper!;
		MockUnityActionop_ImplicitHelper.Instance = this.previousUnityActionImplicitHelper!;
		MockVector3get_oneHelper.Instance = this.previousVector3OneHelper!;
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsManagerHelper!;
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Opener);
		Opener role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(2.0f, role.Loader.GetValue<Opener.OpenerOption, float>(Opener.OpenerOption.Range));
		Assert.Equal(45, role.Loader.GetValue<Opener.OpenerOption, int>(Opener.OpenerOption.ReduceRate));
		Assert.Equal(5, role.Loader.GetValue<Opener.OpenerOption, int>(Opener.OpenerOption.PlusAbility));
	}

	[Fact]
	public void CreateAbility_CreatesCountButtonWithCrewmateLabel()
	{
		// Arrange
		Opener role = createInitializedOpener();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		CountBehavior behavior = Assert.IsType<CountBehavior>(role.Button!.Behavior);
		Assert.Equal(2, behavior.AbilityCount);
		Assert.Same(this.crewmateLabelMaterialMock.Object, this.buttonLabelTextMock.Object.fontMaterial);
	}

	[Fact]
	public void IsAbilityUse_WhenShipStatusIsNull_ReturnsFalse()
	{
		// Arrange
		Opener role = createInitializedOpener();
		setShipStatus(null);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityUse_WhenDoorIsInRangeAndClosed_ReturnsTrue()
	{
		// Arrange
		Opener role = createInitializedOpener();
		Mock<OpenableDoor> doorMock = createDoorMock(3, new Vector3(1.0f, 0f, 0f), false, false);
		Mock<ShipStatus> shipMock = createShipWithDoors([doorMock.Object]);
		setShipStatus(shipMock.Object);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsAbilityUse_WhenDoorIsDeconControl_SkipsDoorAndReturnsFalse()
	{
		// Arrange
		Opener role = createInitializedOpener();
		Mock<OpenableDoor> doorMock = createDoorMock(3, new Vector3(0.5f, 0f, 0f), false, true);
		Mock<ShipStatus> shipMock = createShipWithDoors([doorMock.Object]);
		setShipStatus(shipMock.Object);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityUse_WhenDoorIsOutOfRange_ReturnsFalse()
	{
		// Arrange
		Opener role = createInitializedOpener();
		Mock<OpenableDoor> doorMock = createDoorMock(3, new Vector3(5.0f, 0f, 0f), false, false);
		Mock<ShipStatus> shipMock = createShipWithDoors([doorMock.Object]);
		setShipStatus(shipMock.Object);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityUse_WhenDoorIsOpen_ReturnsFalse()
	{
		// Arrange
		Opener role = createInitializedOpener();
		Mock<OpenableDoor> doorMock = createDoorMock(3, new Vector3(0.5f, 0f, 0f), true, false);
		Mock<ShipStatus> shipMock = createShipWithDoors([doorMock.Object]);
		setShipStatus(shipMock.Object);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAbilityUse_WhenPlayerCannotMove_ReturnsFalse()
	{
		// Arrange
		Opener role = createInitializedOpener();
		this.localPlayerMock.SetupGet(p => p.CanMove).Returns(false);
		Mock<OpenableDoor> doorMock = createDoorMock(3, new Vector3(0.5f, 0f, 0f), false, false);
		Mock<ShipStatus> shipMock = createShipWithDoors([doorMock.Object]);
		setShipStatus(shipMock.Object);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenNoTargetDoor_ReturnsFalse()
	{
		// Arrange
		Opener role = createInitializedOpener();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenTargetDoorExists_OpensDoorSendsRpcAndClearsTarget()
	{
		// Arrange
		Opener role = createInitializedOpener();
		Mock<OpenableDoor> doorMock = createDoorMock(3, new Vector3(0.5f, 0f, 0f), false, false);
		Mock<ShipStatus> shipMock = createShipWithDoors([doorMock.Object]);
		setShipStatus(shipMock.Object);
		if (!role.IsAbilityUse())
		{
			throw new InvalidOperationException("Expected door to be targetable before UseAbility.");
		}
		FieldInfo targetDoorField = typeof(Opener).GetField("targetDoor", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		shipMock.Verify(s => s.RpcUpdateSystem(SystemTypes.Doors, (byte)(3 | 64)), Times.Once);
		doorMock.Verify(d => d.SetDoorway(true), Times.Once);
		Assert.Null(targetDoorField.GetValue(role));
	}

	[Fact]
	public void ResetOnMeetingEnd_ClearsTargetDoor()
	{
		// Arrange
		Opener role = createInitializedOpener();
		Mock<OpenableDoor> doorMock = createDoorMock(3, new Vector3(0.5f, 0f, 0f), false, false);
		Mock<ShipStatus> shipMock = createShipWithDoors([doorMock.Object]);
		setShipStatus(shipMock.Object);
		if (!role.IsAbilityUse())
		{
			throw new InvalidOperationException("Expected door to be targetable before ResetOnMeetingEnd.");
		}
		FieldInfo targetDoorField = typeof(Opener).GetField("targetDoor", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Null(targetDoorField.GetValue(role));
	}

	[Fact]
	public void Update_WhenAllTasksComplete_ReducesCoolTimeAndAddsAbilityCountOnce()
	{
		// Arrange
		Opener role = createInitializedOpener();
		setOptionSelection(role.Loader, RoleAbilityCommonOption.AbilityCoolTime, 0);
		float expectedCoolTime = role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityCoolTime) * (1.0f - (45f / 100f));
		role.Initialize();
		role.CreateAbility();
		CountBehavior behavior = getCountBehavior(role);
		int initialCount = behavior.AbilityCount;
		PlayerControl rolePlayer = createPlayerWithTasks(1, 2, 2);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.Equal(expectedCoolTime, behavior.CoolTime, 3);
		Assert.Equal(initialCount + 5, behavior.AbilityCount);
	}

	[Fact]
	public void Update_WhenCalledTwiceAfterUpgrade_DoesNotAddAbilityCountAgain()
	{
		// Arrange
		Opener role = createInitializedOpener();
		role.CreateAbility();
		CountBehavior behavior = getCountBehavior(role);
		int initialCount = behavior.AbilityCount;
		PlayerControl rolePlayer = createPlayerWithTasks(1, 2, 2);
		role.Update(rolePlayer);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.Equal(initialCount + 5, behavior.AbilityCount);
	}

	[Fact]
	public void Update_WhenTasksIncomplete_DoesNotUpgrade()
	{
		// Arrange
		Opener role = createInitializedOpener();
		role.CreateAbility();
		CountBehavior behavior = getCountBehavior(role);
		int initialCount = behavior.AbilityCount;
		PlayerControl rolePlayer = createPlayerWithTasks(1, 1, 2);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.Equal(initialCount, behavior.AbilityCount);
	}

	[Fact]
	public void Update_WhenNotInTaskPhase_DoesNotUpgrade()
	{
		// Arrange
		setProgressState(GameProgressSystem.Progress.Meeting);
		Opener role = createInitializedOpener();
		role.CreateAbility();
		CountBehavior behavior = getCountBehavior(role);
		int initialCount = behavior.AbilityCount;
		PlayerControl rolePlayer = createPlayerWithTasks(1, 2, 2);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.Equal(initialCount, behavior.AbilityCount);
	}

	[Fact]
	public void Update_WhenPlayerIsDead_DoesNotUpgrade()
	{
		// Arrange
		Opener role = createInitializedOpener();
		role.CreateAbility();
		CountBehavior behavior = getCountBehavior(role);
		int initialCount = behavior.AbilityCount;
		PlayerControl rolePlayer = createPlayerWithTasks(1, 2, 2, true);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.Equal(initialCount, behavior.AbilityCount);
	}

	private static CountBehavior getCountBehavior(Opener role)
	{
		if (role.Button?.Behavior is not CountBehavior behavior)
		{
			throw new InvalidOperationException("Expected Opener button behavior to be CountBehavior.");
		}
		return behavior;
	}

	private static void setProgressState(GameProgressSystem.Progress state)
	{
		ExtremeSystemTypeManager.Instance.CreateOrGet<GameProgressSystem>(ExtremeSystemType.GameProgress);
		GameProgressSystem.Current = GameProgressSystem.Progress.RoleSetUpEnd;
		GameProgressSystem.Current = state;
	}

	private static void setShipStatus(ShipStatus? ship)
	{
		Mock<MockShipStatusget_InstanceHelper> helper = new();
		helper.Setup(x => x.Invoke()).Returns(ship!);
		MockShipStatusget_InstanceHelper.Instance = helper.Object;
	}

	private static void setMeetingHud(MeetingHud? meetingHud)
	{
		Mock<MockMeetingHudget_InstanceHelper> helper = new();
		helper.Setup(x => x.Invoke()).Returns(meetingHud!);
		MockMeetingHudget_InstanceHelper.Instance = helper.Object;
	}

	private static void setExileController(ExileController? exileController)
	{
		Mock<MockExileControllerget_InstanceHelper> helper = new();
		helper.Setup(x => x.Invoke()).Returns(exileController!);
		MockExileControllerget_InstanceHelper.Instance = helper.Object;
	}

	private static Mock<ShipStatus> createShipWithDoors(OpenableDoor[] doors)
	{
		Mock<ShipStatus> shipMock = new(IntPtr.Zero);
		Il2CppReferenceArray<OpenableDoor> doorArray = new(doors);
		shipMock.SetupGet(s => s.AllDoors).Returns(doorArray);
		shipMock.Setup(s => s.RpcUpdateSystem(It.IsAny<SystemTypes>(), It.IsAny<byte>()));
		return shipMock;
	}

	private static Mock<OpenableDoor> createDoorMock(int doorId, Vector3 position, bool isOpen, bool hasDecon)
	{
		Mock<Transform> doorTransform = new(IntPtr.Zero);
		doorTransform.SetupGet(t => t.position).Returns(position);

		Mock<OpenableDoor> doorMock = new(IntPtr.Zero);
		doorMock.SetupGet(d => d.Id).Returns(doorId);
		doorMock.SetupGet(d => d.IsOpen).Returns(isOpen);
		doorMock.SetupGet(d => d.transform).Returns(doorTransform.Object);
		doorMock.Setup(d => d.SetDoorway(It.IsAny<bool>()));
		doorMock.Setup(d => d.GetComponentInChildren<DeconControl>())
			.Returns(hasDecon ? new Mock<DeconControl>(IntPtr.Zero).Object : null!);
		return doorMock;
	}

	private (Mock<TextMeshPro> labelText, Mock<Material> crewMaterial) setupHudManagerMock()
	{
		Mock<GameObject> mockButtonGameObject = new(IntPtr.Zero);
		mockButtonGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));

		Mock<GameObject> mockCoolTextGameObject = new(IntPtr.Zero);
		Mock<Transform> mockCoolTextTransform = new(IntPtr.Zero);
		mockCoolTextTransform.SetupProperty(t => t.localPosition);
		mockCoolTextTransform.SetupProperty(t => t.localScale);
		mockCoolTextGameObject.SetupGet(g => g.transform).Returns(mockCoolTextTransform.Object);

		Mock<GridArrange> mockGridArrange = new(IntPtr.Zero);
		mockGridArrange.Setup(g => g.ArrangeChilds());

		Mock<GameObject> mockParentGameObject = new(IntPtr.Zero);
		mockParentGameObject.SetupGet(g => g.gameObject).Returns(mockParentGameObject.Object);
		mockParentGameObject.Setup(g => g.GetComponent<GridArrange>()).Returns(mockGridArrange.Object);

		Mock<Transform> mockParentTransform = new(IntPtr.Zero);
		mockParentTransform.SetupGet(t => t.gameObject).Returns(mockParentGameObject.Object);

		Mock<Transform> mockTransform = new(IntPtr.Zero);
		mockTransform.SetupGet(t => t.parent).Returns(mockParentTransform.Object);
		mockTransform.Setup(t => t.FindChild(It.IsAny<string>())).Returns((Transform)null!);

		Mock<Material> mockButtonMaterial = new(IntPtr.Zero);
		mockButtonMaterial.Setup(m => m.SetFloat(It.IsAny<string>(), It.IsAny<float>()));

		Mock<Material> mockCrewMaterial = new(IntPtr.Zero);
		Mock<Material> mockUseLabelMaterial = new(IntPtr.Zero);

		Mock<SpriteRenderer> mockGraphic = new(IntPtr.Zero);
		mockGraphic.SetupProperty(s => s.sprite);
		mockGraphic.SetupProperty(s => s.color);
		mockGraphic.SetupProperty(s => s.enabled);
		mockGraphic.SetupGet(s => s.material).Returns(mockButtonMaterial.Object);

		Mock<TextMeshPro> mockLabelText = new(IntPtr.Zero);
		mockLabelText.SetupProperty(t => t.color);
		mockLabelText.SetupProperty(t => t.fontMaterial);
		mockLabelText.SetupProperty(t => t.text);

		Mock<TextMeshPro> mockUseLabelText = new(IntPtr.Zero);
		mockUseLabelText.SetupGet(t => t.fontMaterial).Returns(mockUseLabelMaterial.Object);

		Mock<TextMeshPro> mockCoolText = new(IntPtr.Zero);
		mockCoolText.SetupProperty(t => t.color);
		mockCoolText.SetupProperty(t => t.enableWordWrapping);
		mockCoolText.SetupProperty(t => t.alignment);
		mockCoolText.SetupProperty(t => t.text);
		mockCoolText.SetupGet(t => t.gameObject).Returns(mockCoolTextGameObject.Object);
		mockCoolText.SetupGet(t => t.transform).Returns(mockCoolTextTransform.Object);

		Mock<PersistentCallGroup> mockPersistentCalls = new(IntPtr.Zero);
		mockPersistentCalls.Setup(p => p.Clear());

		Mock<UnityEngine.UI.Button.ButtonClickedEvent> mockOnClick = new(IntPtr.Zero);
		mockOnClick.Setup(e => e.RemoveAllListeners());
		mockOnClick.Setup(e => e.AddListener(It.IsAny<UnityAction>()));
		mockOnClick.SetupGet(e => e.m_PersistentCalls).Returns(mockPersistentCalls.Object);

		FieldInfo? persistentCallsField = typeof(UnityEventBase)
			.GetField("m_PersistentCalls", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		persistentCallsField?.SetValue(mockOnClick.Object, mockPersistentCalls.Object);

		Mock<PassiveButton> mockPassiveButton = new(IntPtr.Zero);
		mockPassiveButton.SetupGet(p => p.OnClick).Returns(mockOnClick.Object);

		Mock<KillButton> mockKillButton = new(IntPtr.Zero);
		mockKillButton.SetupGet(b => b.transform).Returns(mockTransform.Object);
		mockKillButton.SetupGet(b => b.gameObject).Returns(mockButtonGameObject.Object);
		mockKillButton.SetupGet(b => b.graphic).Returns(mockGraphic.Object);
		mockKillButton.SetupGet(b => b.buttonLabelText).Returns(mockLabelText.Object);
		mockKillButton.SetupGet(b => b.cooldownTimerText).Returns(mockCoolText.Object);
		mockKillButton.Setup(b => b.GetComponent<PassiveButton>()).Returns(mockPassiveButton.Object);
		mockKillButton.SetupGet(b => b.isActiveAndEnabled).Returns(true);

		Mock<UseButton> mockUseButton = new(IntPtr.Zero);
		mockUseButton.SetupGet(b => b.buttonLabelText).Returns(mockUseLabelText.Object);
		mockUseButton.SetupGet(b => b.transform).Returns(mockTransform.Object);

		Mock<Sprite> mockSabotageSprite = new(IntPtr.Zero);
		Mock<SpriteRenderer> mockSabotageGraphic = new(IntPtr.Zero);
		mockSabotageGraphic.SetupGet(s => s.sprite).Returns(mockSabotageSprite.Object);

		Mock<SabotageButton> mockSabotageButton = new(IntPtr.Zero);
		mockSabotageButton.SetupGet(b => b.graphic).Returns(mockSabotageGraphic.Object);

		cachedArrangeField.SetValue(null, null);

		Mock<HudManager> hudMock = MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();
		hudMock.SetupGet(h => h.KillButton).Returns(mockKillButton.Object);
		hudMock.SetupGet(h => h.UseButton).Returns(mockUseButton.Object);
		hudMock.SetupGet(h => h.SabotageButton).Returns(mockSabotageButton.Object);

		Mock<MockObjectInstantiateHelper> mockInstantiate = new();
		mockInstantiate
			.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Vector3>(), It.IsAny<Quaternion>()))
			.Returns((UnityEngine.Object original, Vector3 _, Quaternion _) => original);
		MockObjectInstantiateHelper.Instance = mockInstantiate.Object;

		Mock<MockObjectInstantiateHelper5> mockInstantiate5 = new();
		mockInstantiate5
			.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns((UnityEngine.Object original, Transform _) => ReferenceEquals(original, mockUseLabelMaterial.Object) ? mockCrewMaterial.Object : original);
		MockObjectInstantiateHelper5.Instance = mockInstantiate5.Object;

		Mock<MockObjectInstantiateHelper6> mockInstantiate6 = new();
		mockInstantiate6
			.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>(), It.IsAny<bool>()))
			.Returns((UnityEngine.Object original, Transform _, bool _) => original);
		MockObjectInstantiateHelper6.Instance = mockInstantiate6.Object;

		Mock<MockObjectInstantiateHelper7> mockInstantiate7 = new();
		mockInstantiate7
			.Setup(x => x.Invoke(It.IsAny<Material>()))
			.Returns(mockCrewMaterial.Object);
		MockObjectInstantiateHelper7.Instance = mockInstantiate7.Object;

		Mock<MockObjectInstantiateHelper10> mockInstantiate10 = new();
		mockInstantiate10
			.Setup(x => x.Invoke(It.IsAny<Il2CppSystem.Object>(), It.IsAny<Transform>()))
			.Returns((Il2CppSystem.Object original, Transform _) => ReferenceEquals(original, mockUseLabelMaterial.Object) ? mockCrewMaterial.Object : original);
		MockObjectInstantiateHelper10.Instance = mockInstantiate10.Object;

		Mock<MockObjectInstantiateHelper11> mockInstantiate11 = new();
		mockInstantiate11
			.Setup(x => x.Invoke(It.IsAny<Il2CppSystem.Object>(), It.IsAny<Transform>(), It.IsAny<bool>()))
			.Returns((Il2CppSystem.Object original, Transform _, bool _) => original);
		MockObjectInstantiateHelper11.Instance = mockInstantiate11.Object;

		Mock<MockUnityActionop_ImplicitHelper> mockUnityActionImplicit = new();
		mockUnityActionImplicit
			.Setup(x => x.Invoke(It.IsAny<Action>()))
			.Returns((Action action) => action != null ? new UnityAction(IntPtr.Zero) : null!);
		MockUnityActionop_ImplicitHelper.Instance = mockUnityActionImplicit.Object;

		return (mockLabelText, mockCrewMaterial);
	}

	private Opener createInitializedOpener()
	{
		Opener role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}

	private void setOptionSelection<T>(IOptionLoader loader, T optionKey, int selection) where T : struct, Enum
	{
		if (!loader.TryGet(optionKey, out IOption? option) || option is null)
		{
			throw new InvalidOperationException($"Option key '{optionKey}' was not found in loader.");
		}
		this.savedOptionSelections.Add((option, option.Selection));
		option.Selection = selection;
	}

	private static PlayerControl createPlayerWithTasks(byte playerId, int completedCount, int totalCount, bool isDead = false)
	{
		Mock<PlayerControl> playerMock = new(IntPtr.Zero);
		playerMock.SetupGet(p => p.PlayerId).Returns(playerId);

		Mock<NetworkedPlayerInfo> infoMock = new(IntPtr.Zero);
		infoMock.SetupGet(p => p.IsDead).Returns(isDead);
		infoMock.SetupGet(p => p.Disconnected).Returns(false);

		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskListMock = new(IntPtr.Zero);
		taskListMock.SetupGet(l => l.Count).Returns(totalCount);

		List<NetworkedPlayerInfo.TaskInfo> tasks = [];
		for (int i = 0; i < totalCount; i++)
		{
			int index = i;
			Mock<NetworkedPlayerInfo.TaskInfo> taskMock = new(IntPtr.Zero);
			taskMock.SetupGet(t => t.Complete).Returns(index < completedCount);
			taskListMock.Setup(l => l[index]).Returns(taskMock.Object);
			tasks.Add(taskMock.Object);
		}

		int enumeratorIndex = -1;
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>.Enumerator> enumMock = new(IntPtr.Zero);
		enumMock.Setup(e => e.MoveNext()).Returns(() =>
		{
			enumeratorIndex++;
			return enumeratorIndex < tasks.Count;
		});
		enumMock.SetupGet(e => e.Current).Returns(() => tasks[enumeratorIndex]);
		taskListMock.Setup(l => l.GetEnumerator()).Returns(enumMock.Object);

		infoMock.SetupGet(p => p.Tasks).Returns(taskListMock.Object);
		infoMock.SetupGet(p => p.Object).Returns(playerMock.Object);
		playerMock.SetupGet(p => p.Data).Returns(infoMock.Object);
		return playerMock.Object;
	}
}
