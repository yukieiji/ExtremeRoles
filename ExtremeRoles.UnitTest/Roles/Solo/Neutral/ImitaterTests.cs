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
public sealed class ImitaterTests
{
	private readonly Mock<AmongUsClient> mockClient;
	private readonly Mock<PlayerControl> mockLocalPlayer;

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

		if (ExtremeRoles.GameMode.ExtremeGameModeManager.Instance == null)
		{
			ExtremeRoles.GameMode.ExtremeGameModeManager.Create(GameModes.Normal);
		}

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
}
