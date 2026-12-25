using System;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using UnityEngine.Events;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.Event;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Combination.Guesser;
using ExtremeRoles.Roles.Solo;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Impostor.Darkpointer;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ImitaterTests : IDisposable
{
	private static readonly FieldInfo gameModeInstanceField = typeof(ExtremeRoles.GameMode.ExtremeGameModeManager)
		.GetField("<Instance>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly Mock<AmongUsClient> mockClient;
	private readonly Mock<PlayerControl> mockLocalPlayer;
	private readonly object? previousGameModeManager;

	public ImitaterTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupPaletteHelpers();
		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);

		SetupLobbyBehaviourMock();

		mockClient = MockSetupHelper.SetupAmongUsClientMock();
		var mockWriter = new Mock<MessageWriter>(IntPtr.Zero);
		mockClient.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(mockWriter.Object);

		mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)1);

		MockSetupHelper.SetupGameDataMock();

		var mockMeetingHelper = new Mock<MockMeetingHudget_InstanceHelper>();
		mockMeetingHelper.Setup(h => h.Invoke()).Returns((MeetingHud)null!);
		MockMeetingHudget_InstanceHelper.Instance = mockMeetingHelper.Object;

		var mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
		mockTranslation.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns((string id, string defaultStr, Il2CppSystem.Object[] parts) => defaultStr ?? id);

		MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();
		MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();

		SetupGameOptionsManagerMock();
		MockSetupHelper.SetupOptionManager();

		ExtremeRoleManager.CreateNormalRoleOptions();
		ExtremeRoleManager.CreateCombinationRoleOptions();

		var eventManagerField = typeof(EventManager).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static);
		eventManagerField?.SetValue(null, new EventManager());

		ExtremeRoleManager.GameRole.Clear();

		this.previousGameModeManager = gameModeInstanceField.GetValue(null);
		gameModeInstanceField.SetValue(null, null);
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(GameModes.Normal);

		if (ExtremeRolesPlugin.ShipState == null)
		{
			var shipStateProp = typeof(ExtremeRolesPlugin).GetProperty(nameof(ExtremeRolesPlugin.ShipState), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
			shipStateProp?.SetValue(null, new ExtremeRoles.Module.ExtremeShipStatus.ExtremeShipStatus());
		}

		var mockShipStatus = new Mock<ShipStatus>(IntPtr.Zero);
		var emptyTasks = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<NormalPlayerTask>(0);

		mockShipStatus.SetupGet(s => s.CommonTasks).Returns(emptyTasks);
		mockShipStatus.SetupGet(s => s.LongTasks).Returns(emptyTasks);
		mockShipStatus.SetupGet(s => s.ShortTasks).Returns(emptyTasks);

		var mockShipHelper = new Mock<MockShipStatusget_InstanceHelper>();
		mockShipHelper.Setup(h => h.Invoke()).Returns(mockShipStatus.Object);
		MockShipStatusget_InstanceHelper.Instance = mockShipHelper.Object;
	}

	public void Dispose()
	{
		gameModeInstanceField.SetValue(null, this.previousGameModeManager);
	}

	private static void SetupLobbyBehaviourMock()
	{
		var mockLobby = new Mock<LobbyBehaviour>(IntPtr.Zero);
		var mockLobbyHelper = new Mock<MockLobbyBehaviourget_InstanceHelper>();
		mockLobbyHelper.Setup(x => x.Invoke()).Returns(mockLobby.Object);
		MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;
	}

	private static void SetupGameOptionsManagerMock()
	{
		var mockGameOptions = new Mock<IGameOptions>(IntPtr.Zero);
		mockGameOptions.Setup(g => g.GetFloat(It.IsAny<FloatOptionNames>())).Returns(1.0f);
		mockGameOptions.Setup(g => g.GetInt(It.IsAny<Int32OptionNames>())).Returns(1);
		mockGameOptions.Setup(g => g.GetBool(It.IsAny<BoolOptionNames>())).Returns(false);

		var mockGameOptionsManager = new Mock<GameOptionsManager>(IntPtr.Zero);
		mockGameOptionsManager.SetupGet(g => g.CurrentGameOptions).Returns(mockGameOptions.Object);

		var mockOptionsMgrHelper = new Mock<MockGameOptionsManagerget_InstanceHelper>();
		mockOptionsMgrHelper.Setup(h => h.Invoke()).Returns(mockGameOptionsManager.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = mockOptionsMgrHelper.Object;
	}

	private static void InitializeRole(SingleRoleBase role, byte playerId = 1)
	{
		role.CreateRoleAllOption();
		role.Initialize();

		ExtremeRoleManager.GameRole[playerId] = role;
	}

	[Fact]
	public void Initialize_RegistersOptionsAndProperties()
	{
		// Arrange
		var role = new Imitater();

		// Act
		InitializeRole(role);

		// Assert
		Assert.Equal(ExtremeRoleId.Imitater, role.Core.Id);
		Assert.True(role.IsNeutral());
		Assert.NotNull(role.AbilityClass);
	}

	private static ExtremeAbilityButton CreateDummyButton()
	{
		SetupHudManagerMock();
		var mockBehavior = new Mock<BehaviorBase>("Test", null!);
		var mockActivator = new Mock<IButtonAutoActivator>();
		return new ExtremeAbilityButton(mockBehavior.Object, mockActivator.Object, KeyCode.F);
	}

	private static void SetupHudManagerMock()
	{
		if (MockVector3get_oneHelper.Instance == null)
		{
			var mockOne = new Mock<MockVector3get_oneHelper>();
			mockOne.Setup(x => x.Invoke()).Returns(new Vector3(1f, 1f, 1f));
			MockVector3get_oneHelper.Instance = mockOne.Object;
		}

		var mockObjectImplicitInt = new Mock<Il2CppSystem.MockObjectop_ImplicitHelper6>();
		mockObjectImplicitInt.Setup(x => x.Invoke(It.IsAny<int>())).Returns(new Mock<Il2CppSystem.Object>(IntPtr.Zero).Object);
		Il2CppSystem.MockObjectop_ImplicitHelper6.Instance = mockObjectImplicitInt.Object;

		var mockGameObject = new Mock<GameObject>(IntPtr.Zero);
		mockGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));

		var mockGridArrange = new Mock<GridArrange>(IntPtr.Zero);
		mockGridArrange.Setup(g => g.ArrangeChilds());

		var mockParentGameObject = new Mock<GameObject>(IntPtr.Zero);
		mockParentGameObject.Setup(g => g.GetComponent<GridArrange>()).Returns(mockGridArrange.Object);

		var mockParentTransform = new Mock<Transform>(IntPtr.Zero);
		mockParentTransform.SetupGet(t => t.gameObject).Returns(mockParentGameObject.Object);

		var mockTransform = new Mock<Transform>(IntPtr.Zero);
		mockTransform.SetupGet(t => t.parent).Returns(mockParentTransform.Object);
		mockTransform.Setup(t => t.FindChild(It.IsAny<string>())).Returns((Transform)null!);

		var mockMaterial = new Mock<Material>(IntPtr.Zero);
		mockMaterial.Setup(m => m.SetFloat(It.IsAny<string>(), It.IsAny<float>()));

		var mockSpriteRenderer = new Mock<SpriteRenderer>(IntPtr.Zero);
		mockSpriteRenderer.SetupProperty(s => s.sprite);
		mockSpriteRenderer.SetupProperty(s => s.color);
		mockSpriteRenderer.SetupProperty(s => s.enabled);
		mockSpriteRenderer.SetupGet(s => s.material).Returns(mockMaterial.Object);

		var mockLabelText = new Mock<TMPro.TextMeshPro>(IntPtr.Zero);
		mockLabelText.SetupProperty(t => t.color);
		mockLabelText.SetupProperty(t => t.fontMaterial);
		mockLabelText.SetupProperty(t => t.text);
		mockLabelText.SetupGet(t => t.transform).Returns(mockTransform.Object);

		var mockCoolText = new Mock<TMPro.TextMeshPro>(IntPtr.Zero);
		mockCoolText.SetupProperty(t => t.color);
		mockCoolText.SetupProperty(t => t.enableWordWrapping);
		mockCoolText.SetupProperty(t => t.text);
		mockCoolText.SetupGet(t => t.gameObject).Returns(mockGameObject.Object);
		mockCoolText.SetupGet(t => t.transform).Returns(mockTransform.Object);

		var mockPersistentCallGroup = new Mock<PersistentCallGroup>(IntPtr.Zero);
		mockPersistentCallGroup.Setup(p => p.Clear());

		var mockOnClick = new Mock<UnityEngine.UI.Button.ButtonClickedEvent>(IntPtr.Zero);
		mockOnClick.Setup(e => e.RemoveAllListeners());
		mockOnClick.Setup(e => e.AddListener(It.IsAny<UnityAction>()));
		mockOnClick.SetupGet(e => e.m_PersistentCalls).Returns(mockPersistentCallGroup.Object);

		var mockPassiveButton = new Mock<PassiveButton>(IntPtr.Zero);
		mockPassiveButton.SetupGet(p => p.OnClick).Returns(mockOnClick.Object);

		var mockKillButton = new Mock<KillButton>(IntPtr.Zero);
		mockKillButton.SetupGet(b => b.transform).Returns(mockTransform.Object);
		mockKillButton.SetupGet(b => b.gameObject).Returns(mockGameObject.Object);
		mockKillButton.SetupGet(b => b.graphic).Returns(mockSpriteRenderer.Object);
		mockKillButton.SetupGet(b => b.buttonLabelText).Returns(mockLabelText.Object);
		mockKillButton.SetupGet(b => b.cooldownTimerText).Returns(mockCoolText.Object);
		mockKillButton.Setup(b => b.GetComponent<PassiveButton>()).Returns(mockPassiveButton.Object);
		mockKillButton.SetupGet(b => b.isActiveAndEnabled).Returns(true);

		var mockUseButton = new Mock<UseButton>(IntPtr.Zero);
		mockUseButton.SetupGet(b => b.buttonLabelText).Returns(mockLabelText.Object);
		mockUseButton.SetupGet(b => b.transform).Returns(mockTransform.Object);

		var mockInstantiate5 = new Mock<MockObjectInstantiateHelper5>();
		mockInstantiate5.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns((UnityEngine.Object original, Transform parent) => original);
		MockObjectInstantiateHelper5.Instance = mockInstantiate5.Object;

		var mockInstantiate10 = new Mock<MockObjectInstantiateHelper10>();
		mockInstantiate10.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns((UnityEngine.Object original, Transform parent) => original);
		MockObjectInstantiateHelper10.Instance = mockInstantiate10.Object;

		var mockUnityActionImplicit = new Mock<MockUnityActionop_ImplicitHelper>();
		mockUnityActionImplicit.Setup(x => x.Invoke(It.IsAny<Action>()))
			.Returns((Action action) => action != null ? new UnityAction(IntPtr.Zero) : null!);
		MockUnityActionop_ImplicitHelper.Instance = mockUnityActionImplicit.Object;

		var mockHud = MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();
		mockHud.SetupGet(h => h.KillButton).Returns(mockKillButton.Object);
		mockHud.SetupGet(h => h.UseButton).Returns(mockUseButton.Object);
	}

	[Fact]
	public void TryKilledFrom_WhenAttackerValid_BlocksKillAndReturnsFalse()
	{
		// Arrange
		var role = new Imitater();
		InitializeRole(role, 1);
		role.Button = CreateDummyButton();

		var attackerRole = new SpecialImpostor();
		InitializeRole(attackerRole, 2);

		var mockRolePlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockRolePlayer.SetupGet(p => p.PlayerId).Returns((byte)1);

		var mockAttackerPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockAttackerPlayer.SetupGet(p => p.PlayerId).Returns((byte)2);

		var handler = (ImitaterAbilityHandler)role.AbilityClass!;

		// Act
		bool result = handler.TryKilledFrom(mockRolePlayer.Object, mockAttackerPlayer.Object);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void TryKilledFrom_WhenAttackerNull_ReturnsTrue()
	{
		// Arrange
		var role = new Imitater();
		InitializeRole(role, 1);
		role.Button = CreateDummyButton();

		var mockRolePlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockRolePlayer.SetupGet(p => p.PlayerId).Returns((byte)1);

		var handler = (ImitaterAbilityHandler)role.AbilityClass!;

		// Act
		bool result = handler.TryKilledFrom(mockRolePlayer.Object, null!);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void TryGetExtractInheritedRole_ValidRoles_ReturnsTrue()
	{
		// Arrange & Act & Assert
		Assert.True(Imitater.TryGetExtractInheritedRole(new Sheriff(), out var extractedSheriff));
		Assert.NotNull(extractedSheriff);

		Assert.True(Imitater.TryGetExtractInheritedRole(new VanillaRoleWrapper(RoleTypes.Crewmate), out var extractedVanilla));
		Assert.NotNull(extractedVanilla);
	}

	[Fact]
	public void CheckAbility_WhenNoTargetSet_ReturnsFalse()
	{
		// Arrange
		var role = new Imitater();
		InitializeRole(role, 1);
		role.Button = CreateDummyButton();

		// Act
		bool canUse = role.CheckAbility();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsEvilGuesserWithDarkpointer_ReturnsImpostorGuesser()
	{
		// Arrange
		var evilGuesser = (Guesser)ExtremeRoleManager.CombRole[(byte)CombinationRoleType.Guesser]
			.GetRole((int)ExtremeRoleId.Guesser, RoleTypes.Impostor);
		evilGuesser.CanHasAnotherRole = true;
		evilGuesser.Initialize();

		var darkpointer = new DarkpointerRole();
		darkpointer.Initialize();
		evilGuesser.SetAnotherRole(darkpointer);

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(evilGuesser, out var extractedRole);

		// Assert
		Assert.True(result);
		Assert.NotNull(extractedRole);
		Assert.IsType<Guesser>(extractedRole);
		Assert.True(extractedRole.IsImpostor());
		Assert.True(extractedRole.CanKill);
		Assert.True(extractedRole.UseVent);
		Assert.True(extractedRole.UseSabotage);
		Assert.False(extractedRole.HasTask);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsNiceGuesser_ReturnsCrewmateGuesser()
	{
		// Arrange
		var niceGuesser = (Guesser)ExtremeRoleManager.CombRole[(byte)CombinationRoleType.Guesser]
			.GetRole((int)ExtremeRoleId.Guesser, RoleTypes.Crewmate);
		niceGuesser.Initialize();

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(niceGuesser, out var extractedRole);

		// Assert
		Assert.True(result);
		Assert.NotNull(extractedRole);
		Assert.IsType<Guesser>(extractedRole);
		Assert.True(extractedRole.IsCrewmate());
		Assert.False(extractedRole.CanKill);
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsImpostorConstCombRole_ReturnsImpostorRole()
	{
		// Arrange
		var assassin = new Assassin();

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(assassin, out var extractedRole);

		// Assert
		Assert.True(result);
		Assert.NotNull(extractedRole);
		Assert.Equal(ExtremeRoleId.Assassin, extractedRole.Core.Id);
		Assert.True(extractedRole.IsImpostor());
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsNull_ReturnsFalse()
	{
		// Arrange
		SingleRoleBase? targetRole = null;

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(targetRole, out var extractedRole);

		// Assert
		Assert.False(result);
		Assert.Null(extractedRole);
	}

	private sealed class UnknownTestRole : SingleRoleBase
	{
		public UnknownTestRole() : base(
			RoleArgs.BuildCrewmate(ExtremeRoleId.Null, ColorPalette.NeutralColor))
		{
		}

		protected override void CreateSpecificOption(ExtremeRoles.Module.CustomOption.Factory.AutoParentSetOptionCategoryFactory factory)
		{
		}

		protected override void RoleSpecificInit()
		{
		}
	}

	[Fact]
	public void TryGetExtractInheritedRole_WhenTargetIsUnknownRole_ReturnsFalse()
	{
		// Arrange
		var unknownRole = new UnknownTestRole();

		// Act
		bool result = Imitater.TryGetExtractInheritedRole(unknownRole, out var extractedRole);

		// Assert
		Assert.False(result);
		Assert.Null(extractedRole);
	}

	[Fact]
	public void InheritTargetRole_WhenTargetIsEvilGuesserWithDarkpointer_BecomesEvilGuesserWithoutAnotherRole()
	{
		// Arrange
		byte imitaterPlayerId = 1;
		byte targetPlayerId = 2;
		int expectedControlId = 42;

		var imitater = new Imitater();
		imitater.SetControlId(expectedControlId);
		imitater.Initialize();
		imitater.Button = CreateDummyButton();
		ExtremeRoleManager.GameRole[imitaterPlayerId] = imitater;

		var evilGuesser = (Guesser)ExtremeRoleManager.CombRole[(byte)CombinationRoleType.Guesser]
			.GetRole((int)ExtremeRoleId.Guesser, RoleTypes.Impostor);
		evilGuesser.CanHasAnotherRole = true;
		evilGuesser.Initialize();

		var darkpointer = new DarkpointerRole();
		darkpointer.Initialize();
		evilGuesser.SetAnotherRole(darkpointer);
		ExtremeRoleManager.GameRole[targetPlayerId] = evilGuesser;

		// Act
		Imitater.InheritTargetRole(imitaterPlayerId, targetPlayerId);

		// Assert
		var newRole = ExtremeRoleManager.GameRole[imitaterPlayerId];
		var newGuesser = Assert.IsType<Guesser>(newRole);
		Assert.True(newGuesser.IsImpostor());
		Assert.Equal("EvilGuesser", newGuesser.RoleName);
		Assert.True(newGuesser.CanKill);
		Assert.Null(newGuesser.AnotherRole);
		Assert.False(newGuesser.CanHasAnotherRole);
		Assert.Equal(expectedControlId, newGuesser.GameControlId);
	}

	[Fact]
	public void InheritTargetRole_WhenTargetIsVanillaRoleWithAnotherRole_BecomesCleanVanillaRoleWithoutAnotherRole()
	{
		// Arrange
		byte imitaterPlayerId = 1;
		byte targetPlayerId = 2;

		var imitater = new Imitater();
		imitater.Initialize();
		imitater.Button = CreateDummyButton();
		ExtremeRoleManager.GameRole[imitaterPlayerId] = imitater;

		var vanillaRole = new VanillaRoleWrapper(RoleTypes.Shapeshifter);
		vanillaRole.CanHasAnotherRole = true;
		var darkpointer = new DarkpointerRole();
		darkpointer.Initialize();
		vanillaRole.SetAnotherRole(darkpointer);
		ExtremeRoleManager.GameRole[targetPlayerId] = vanillaRole;

		// Act
		Imitater.InheritTargetRole(imitaterPlayerId, targetPlayerId);

		// Assert
		var newRole = ExtremeRoleManager.GameRole[imitaterPlayerId];
		var newVanillaRole = Assert.IsType<VanillaRoleWrapper>(newRole);
		Assert.NotSame(vanillaRole, newVanillaRole);
		Assert.Equal(RoleTypes.Shapeshifter, newVanillaRole.VanilaRoleId);
		Assert.True(newVanillaRole.IsImpostor());
		Assert.Null(newVanillaRole.AnotherRole);
		Assert.False(newVanillaRole.CanHasAnotherRole);
	}

	[Fact]
	public void AbilityFlow_CoversNullTargetResetCleanUpAndKyugenKill()
	{
		// Arrange
		var role = new Imitater();
		InitializeRole(role, 1);
		role.Button = CreateDummyButton();
		var targetRole = new SpecialImpostor();
		ExtremeRoleManager.GameRole[2] = targetRole;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		var targetField = typeof(Imitater).GetField("tmpTargetPlayer", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act - UseAbility with null target returns false
		bool nullUse = role.UseAbility();

		// Act - UseAbility with target sets targetPlayer; CleanUp with dead/invalid resets
		targetField.SetValue(role, p2.Object);
		bool validUse = role.UseAbility();
		role.CleanUp();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Act - IsSameTeam
		var other = new Imitater();
		role.SetControlId(1);
		other.SetControlId(2);
		bool same = role.IsSameTeam(role);
		bool diff = role.IsSameTeam(other);

		// Act - TryKilledFrom with non-extractable role returns true
		var unknown = new UnknownTestRole();
		ExtremeRoleManager.GameRole[3] = unknown;
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "Unk", Vector3.zero, false, false);
		var handler = (ImitaterAbilityHandler)role.AbilityClass!;
		bool allowedFromUnknown = handler.TryKilledFrom(mockLocalPlayer.Object, p3.Object);

		// Assert
		Assert.False(nullUse);
		Assert.True(validUse);
		Assert.True(same);
		Assert.False(diff);
		Assert.True(allowedFromUnknown);
	}

	[Fact]
	public void CreateAbility_IsAbilityUse_CheckAbility_AndKyugenKill_CoverRemainingBranches()
	{
		// Arrange
		SetupHudManagerMock();
		var spriteCacheField = typeof(LruCache<string, Sprite>).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;
		var prevSprite = spriteCacheField.GetValue(null);
		var prevBundles = (System.Collections.Generic.Dictionary<string, AssetBundle>)
			typeof(ExtremeRoles.Resources.UnityObjectLoader)
				.GetField("cachedBundle", BindingFlags.NonPublic | BindingFlags.Static)!
				.GetValue(null)!;
		var bundleBackup = new System.Collections.Generic.Dictionary<string, AssetBundle>(prevBundles);
		var typeFromPointer = typeof(Il2CppInterop.Runtime.Il2CppType)
			.GetMethod("TypeFromPointerInternal", BindingFlags.NonPublic | BindingFlags.Static)!;
		var typeMock = new Mock<Il2CppSystem.Type>(IntPtr.Zero);
		using var hook = new MonoMod.RuntimeDetour.Hook(
			typeFromPointer,
			(Func<Func<IntPtr, string, bool, Il2CppSystem.Type>, IntPtr, string, bool, Il2CppSystem.Type>)((_, _, _, _) => typeMock.Object));
		var prevPlayersMask = MockConstantsget_PlayersOnlyMaskHelper.Instance;
		var prevShipMask = MockConstantsget_ShipAndObjectsMaskHelper.Instance;
		var prevAnyNonTrig = MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance;
		var prevAllPlayers = MockPlayerControlget_AllPlayerControlsHelper.Instance;
		var prevGameData = MockGameDataget_InstanceHelper.Instance;
		var prevVecNorm = MockVector2get_normalizedHelper.Instance;
		try
		{
			var spriteMock = new Mock<Sprite>(IntPtr.Zero);
			var bundleMock = new Mock<AssetBundle>(IntPtr.Zero);
			bundleMock.Setup(b => b.LoadAsset(It.IsAny<string>(), It.IsAny<Il2CppSystem.Type>())).Returns(spriteMock.Object);
			prevBundles[ExtremeRoles.Resources.ObjectPath.GetRoleAssetPath(ExtremeRoleId.Imitater)] = bundleMock.Object;

			var maskHelper = new Mock<MockConstantsget_PlayersOnlyMaskHelper>();
			maskHelper.Setup(h => h.Invoke()).Returns(0);
			MockConstantsget_PlayersOnlyMaskHelper.Instance = maskHelper.Object;
			var shipMask = new Mock<MockConstantsget_ShipAndObjectsMaskHelper>();
			shipMask.Setup(h => h.Invoke()).Returns(0);
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = shipMask.Object;
			var nonTrig = new Mock<MockPhysicsHelpersAnyNonTriggersBetweenHelper>();
			nonTrig.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>())).Returns(false);
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = nonTrig.Object;
			var vecNorm = new Mock<MockVector2get_normalizedHelper>();
			vecNorm.Setup(h => h.Invoke(ref It.Ref<Vector2>.IsAny)).Returns(Vector2.zero);
			MockVector2get_normalizedHelper.Instance = vecNorm.Object;

			var role = new Imitater();
			InitializeRole(role, 1);
			var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "ImpTarget", Vector3.zero, false, false);
			var (_, localInfo) = RoleTestContext.CreatePlayerMock(1, "Imitater", Vector3.zero, false, false);
			var localAnim = new Mock<PlayerAnimations>(IntPtr.Zero);
			localAnim.Setup(a => a.IsPlayingAnyLadderAnimation()).Returns(false);
			localAnim.Setup(a => a.IsPlayingEnterVentAnimation()).Returns(false);
			var localPhys = new Mock<PlayerPhysics>(IntPtr.Zero);
			localPhys.SetupGet(p => p.Animations).Returns(localAnim.Object);
			mockLocalPlayer.SetupGet(p => p.MyPhysics).Returns(localPhys.Object);
			mockLocalPlayer.SetupGet(p => p.Data).Returns(localInfo.Object);
			mockLocalPlayer.SetupGet(p => p.CanMove).Returns(true);
			mockLocalPlayer.SetupGet(p => p.moveable).Returns(true);
			mockLocalPlayer.Setup(p => p.GetTruePosition()).Returns(Vector2.zero);
			localInfo.SetupGet(d => d.Object).Returns(mockLocalPlayer.Object);
			ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
			ExtremeRoles.Performance.PlayerCache.AddPlayerControl(mockLocalPlayer.Object);
			ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
			var allList = RoleTestContext.CreateIl2CppListMock(mockLocalPlayer.Object, p2.Object);
			var allHelper = new Mock<MockPlayerControlget_AllPlayerControlsHelper>();
			allHelper.Setup(h => h.Invoke()).Returns(allList.Object);
			MockPlayerControlget_AllPlayerControlsHelper.Instance = allHelper.Object;
			var gdMock = new Mock<GameData>(IntPtr.Zero);
			gdMock.SetupGet(g => g.AllPlayers).Returns(RoleTestContext.CreateIl2CppListMock(localInfo.Object, p2Info.Object).Object);
			gdMock.Setup(g => g.GetPlayerById(1)).Returns(localInfo.Object);
			gdMock.Setup(g => g.GetPlayerById(2)).Returns(p2Info.Object);
			var gdHelper = new Mock<MockGameDataget_InstanceHelper>();
			gdHelper.Setup(h => h.Invoke()).Returns(gdMock.Object);
			MockGameDataget_InstanceHelper.Instance = gdHelper.Object;
			ExtremeRoles.Module.CustomMonoBehaviour.PlayerOutLine.ClearCache();

			// Act
			role.CreateAbility();
			bool canUse = role.IsAbilityUse();
			bool used = role.UseAbility();
			bool checkOk = role.CheckAbility();
			role.CleanUp();
			Imitater.KyugenKill(2, 1);
			var handler = (ImitaterAbilityHandler)role.AbilityClass!;
			mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)2);
			bool selfAttackBlocked = handler.TryKilledFrom(p2.Object, mockLocalPlayer.Object);
			mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)1);

			// Assert
			Assert.NotNull(role.Button);
			Assert.True(canUse);
			Assert.True(used);
			Assert.True(checkOk);
			Assert.False(selfAttackBlocked);
		}
		finally
		{
			MockVector2get_normalizedHelper.Instance = prevVecNorm!;
			MockGameDataget_InstanceHelper.Instance = prevGameData!;
			MockPlayerControlget_AllPlayerControlsHelper.Instance = prevAllPlayers!;
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = prevAnyNonTrig!;
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = prevShipMask!;
			MockConstantsget_PlayersOnlyMaskHelper.Instance = prevPlayersMask!;
			prevBundles.Clear();
			foreach (var (k, v) in bundleBackup)
			{
				prevBundles[k] = v;
			}
			typeof(LruCache<string, Sprite>).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, prevSprite);
		}
	}
}
