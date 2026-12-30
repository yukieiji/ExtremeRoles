using System;
using System.Reflection;

using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.AutoActivator;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Solo;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TraitorTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockMapBehaviourget_InstanceHelper? previousMapHelper;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;
	private readonly MockDestroyableSingletonget_InstanceHelper<RoleManager>? previousRoleManagerHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>? previousRoleManagerExistsHelper;

	public TraitorTests()
	{
		this.previousMapHelper = MockMapBehaviourget_InstanceHelper.Instance;
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		this.previousRoleManagerExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.TestButton);
			setMapBehaviour(null);
			setMinigame(null);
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
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjects!;
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
		MockDestroyableSingletonget_InstanceExistsHelper<RoleManager>.Instance = this.previousRoleManagerExistsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void TraitorManager_GetRole_EnablesMultiAssignAndReturnsClone()
	{
		// Arrange
		TraitorManager manager = new();
		manager.CreateRoleAllOption();

		// Act
		MultiAssignRoleBase? matched = manager.GetRole((int)ExtremeRoleId.Traitor, RoleTypes.Crewmate);
		MultiAssignRoleBase? mismatched = manager.GetRole((int)ExtremeRoleId.Sheriff, RoleTypes.Crewmate);

		// Assert
		Assert.NotNull(matched);
		Assert.True(matched.CanHasAnotherRole);
		Assert.Equal(ExtremeRoleId.Traitor, matched.Core.Id);
		Assert.Null(mismatched);
	}

	[Fact]
	public void TraitorManager_AssignSetUpInit_SetsCanHasAnotherRoleOnAllRoles()
	{
		// Arrange
		TraitorManager manager = new();
		manager.CreateRoleAllOption();
		typeof(TraitorManager)
			.GetMethod("CommonInit", BindingFlags.NonPublic | BindingFlags.Instance)!
			.Invoke(manager, null);

		// Act
		manager.AssignSetUpInit(1);

		// Assert
		Assert.True(manager.Roles.Count >= 1);
		Assert.All(manager.Roles, r => Assert.True(r.CanHasAnotherRole));
	}

	[Fact]
	public void OverrideAnotherRoleSetting_ConvertsToNeutralAndClearsAnotherRole()
	{
		// Arrange
		setupTraitorDescriptionMocks();
		Traitor role = createInitializedTraitor();
		role.SetControlId(5);
		SpecialCrew crew = new();
		crew.SetControlId(5);
		role.AnotherRole = crew;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		role.OverrideAnotherRoleSetting();
		string intro = role.GetIntroDescription();
		string full = role.GetFullDescription();

		// Assert
		Assert.False(role.CanHasAnotherRole);
		Assert.Equal(ExtremeRoleType.Neutral, role.Core.Team);
		Assert.Null(role.AnotherRole);
		Assert.Contains("SpecialCrew", intro);
		Assert.Contains("SpecialCrew", full);
	}

	[Fact]
	public void IsAbilityUse_BeforeKill_ReturnsFalse()
	{
		// Arrange
		Traitor role = createInitializedTraitor();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void TryRolePlayerKillTo_EnablesAbilityUse()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool killResult = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		bool afterKill = role.IsAbilityUse();

		// Assert
		Assert.True(killResult);
		Assert.True(afterKill);
	}

	[Fact]
	public void CheckAbility_WhenAdminActive_ReturnsTrue()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		Mock<MapBehaviour> map = new(IntPtr.Zero);
		map.SetupGet(m => m.isActiveAndEnabled).Returns(true);
		setMapBehaviour(map.Object);

		// Act
		bool active = role.CheckAbility();

		// Assert
		Assert.True(active);
	}

	[Fact]
	public void CleanUp_WhenAdminMode_ClosesMap()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		Mock<MapBehaviour> map = new(IntPtr.Zero);
		map.SetupGet(m => m.isActiveAndEnabled).Returns(true);
		setMapBehaviour(map.Object);

		// Act
		role.CleanUp();

		// Assert
		map.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void CheckAbility_WhenSecurityModeAndMinigamePresent_ReturnsTrue()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		typeof(Traitor)
			.GetField("curAbilityType", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Security);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		setMinigame(minigame.Object);

		// Act
		bool active = role.CheckAbility();

		// Assert
		Assert.True(active);
	}

	[Fact]
	public void CleanUp_WhenSecurityMode_ClosesMinigame()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		typeof(Traitor)
			.GetField("curAbilityType", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Security);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		typeof(Traitor)
			.GetField("minigame", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, minigame.Object);

		// Act
		role.CleanUp();

		// Assert
		minigame.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void IsSameTeam_UsesNeutralSameTeamLogic()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.Core.Team = ExtremeRoleType.Neutral;
		role.SetControlId(3);
		Traitor same = createInitializedTraitor();
		same.Core.Team = ExtremeRoleType.Neutral;
		same.SetControlId(3);
		SpecialImpostor imp = new();

		// Act
		bool withSame = role.IsSameTeam(same);
		bool withImp = role.IsSameTeam(imp);

		// Assert
		Assert.True(withSame);
		Assert.False(withImp);
	}

	[Fact]
	public void CreateAbility_CreatesBatteryAbilityButton()
	{
		// Arrange
		Mock<UseButtonSettings> ubs = new(IntPtr.Zero);
		ubs.SetupGet(u => u.Image).Returns(new Mock<Sprite>(IntPtr.Zero).Object);
		Mock<Il2CppSystem.Collections.Generic.Dictionary<ImageNames, UseButtonSettings>> dict = new(IntPtr.Zero);
		dict.Setup(d => d[It.IsAny<ImageNames>()]).Returns(ubs.Object);
		Mock<UseButton> useBtn = new(IntPtr.Zero);
		useBtn.SetupGet(b => b.fastUseSettings).Returns(dict.Object);
		useBtn.SetupGet(b => b.buttonLabelText).Returns(this.context.HudMock.Object.UseButton.buttonLabelText);
		useBtn.SetupGet(b => b.transform).Returns(this.context.HudMock.Object.UseButton.transform);
		this.context.HudMock.SetupGet(h => h.UseButton).Returns(useBtn.Object);
		Mock<IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(ByteOptionNames.MapId)).Returns((byte)0);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		MockGameOptionsManagerget_InstanceHelper? prevOpts = MockGameOptionsManagerget_InstanceHelper.Instance;
		Mock<MockGameOptionsManagerget_InstanceHelper> optsHelper = new();
		optsHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optsHelper.Object;
		Traitor role = createInitializedTraitor();

		try
		{
			// Act
			role.CreateAbility();

			// Assert
			Assert.NotNull(role.Button);
			Assert.IsType<BatteryBehavior>(role.Button.Behavior);
		}
		finally
		{
			MockGameOptionsManagerget_InstanceHelper.Instance = prevOpts!;
		}
	}

	[Theory]
	[InlineData(Traitor.AbilityType.Security)]
	[InlineData(Traitor.AbilityType.Vital)]
	public void UseAbility_WhenTargetPrefabIsNull_ReturnsFalse(Traitor.AbilityType abilityType)
	{
		// Arrange
		Mock<RoleManager> roleMgr = MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();
		roleMgr.Setup(r => r.GetRole(RoleTypes.Scientist)).Returns((RoleBehaviour)null!);
		Traitor role = createInitializedTraitor();
		role.Button = createBatteryButton(new Mock<Sprite>(IntPtr.Zero).Object);
		Mock<MockObjectFindObjectsOfTypeHelper3> emptyFind = new();
		emptyFind.Setup(f => f.Invoke<SystemConsole>()).Returns(new Il2CppReferenceArray<SystemConsole>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = emptyFind.Object;
		typeof(Traitor)
			.GetField("nextUseAbilityType", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, abilityType);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IntroEndSetUp_SendsReplaceVanillaRoleRpc()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.Button = createBatteryButton(new Mock<Sprite>(IntPtr.Zero).Object);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<RoleManager> roleMgr = MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();
		roleMgr.Setup(r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<RoleTypes>()));
		this.context.ResetRpcBuffers();

		// Act
		role.IntroEndSetUp();

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void ResetOnMeetingStart_HidesChargeTextAndClosesMinigameAndMap()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.Button = createBatteryButton(new Mock<Sprite>(IntPtr.Zero).Object);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		Mock<MapBehaviour> map = new(IntPtr.Zero);
		setMapBehaviour(map.Object);
		Mock<GameObject> chargeGo = new(IntPtr.Zero);
		chargeGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TextMeshPro> chargeText = new(IntPtr.Zero);
		chargeText.SetupGet(t => t.gameObject).Returns(chargeGo.Object);
		typeof(Traitor)
			.GetField("chargeTime", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, chargeText.Object);
		typeof(Traitor)
			.GetField("minigame", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, minigame.Object);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		chargeGo.Verify(g => g.SetActive(false), Times.Once);
		minigame.Verify(m => m.Close(), Times.Once);
		map.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void Update_WithChargeTimeText_HidesWhenInactive()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.Button = createBatteryButton(new Mock<Sprite>(IntPtr.Zero).Object);
		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TextMeshPro> chargeText = new(IntPtr.Zero);
		chargeText.SetupGet(t => t.gameObject).Returns(go.Object);
		chargeText.SetupProperty(t => t.text);
		typeof(Traitor)
			.GetField("chargeTime", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, chargeText.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		go.Verify(g => g.SetActive(false), Times.Once);
	}

	[Theory]
	[InlineData(Traitor.AbilityType.Security)]
	[InlineData(Traitor.AbilityType.Vital)]
	public void IsAbilityUse_AfterKillWhenNoMinigame_ReturnsTrue(Traitor.AbilityType abilityType)
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		setMinigame(null);
		typeof(Traitor)
			.GetField("nextUseAbilityType", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, abilityType);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void CheckAbility_WhenVitalModeAndMinigamePresent_ReturnsTrue()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		typeof(Traitor)
			.GetField("curAbilityType", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Vital);
		setMinigame(new Mock<Minigame>(IntPtr.Zero).Object);

		// Act
		bool active = role.CheckAbility();

		// Assert
		Assert.True(active);
	}

	[Fact]
	public void CleanUp_WhenVitalMode_ClosesMinigame()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		typeof(Traitor)
			.GetField("curAbilityType", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Vital);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		typeof(Traitor)
			.GetField("minigame", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, minigame.Object);

		// Act
		role.CleanUp();

		// Assert
		minigame.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void OverrideAnotherRoleSetting_WithVanillaRole_UsesRoleName()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.SetControlId(9);
		VanillaRoleWrapper vanilla = new(RoleTypes.Engineer);
		role.AnotherRole = vanilla;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		role.OverrideAnotherRoleSetting();
		string crewStr = (string)typeof(Traitor)
			.GetField("crewRoleStr", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(role)!;

		// Assert
		Assert.Equal(vanilla.GetRoleName(), crewStr);
		Assert.Null(role.AnotherRole);
	}

	[Fact]
	public void OverrideAnotherRoleSetting_WithAbilityAndResetRole_CallsMeetingResetAndAllReset()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.SetControlId(9);
		Mock<SingleRoleBase> another = new();
		another.As<IRoleAbility>();
		var meetingReset = another.As<IRoleResetMeeting>();
		var specialReset = another.As<IRoleSpecialReset>();
		another.Object.SetControlId(9);
		typeof(SingleRoleBase)
			.GetField("<Core>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)
			?.SetValue(another.Object, new RoleCore(ExtremeRoleId.Sheriff, ExtremeRoleType.Crewmate, Color.white));
		role.AnotherRole = another.Object;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		PlayerCache.AddPlayerControl(this.context.LocalPlayerMock.Object);
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		role.OverrideAnotherRoleSetting();

		// Assert
		meetingReset.Verify(r => r.ResetOnMeetingStart(), Times.Once);
		specialReset.Verify(r => r.AllReset(this.context.LocalPlayerMock.Object), Times.Once);
		Assert.Null(role.AnotherRole);
	}

	[Fact]
	public void Update_WithActiveChargeTime_ShowsCeilingTimer()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		ExtremeAbilityButton button = createBatteryButton(new Mock<Sprite>(IntPtr.Zero).Object);
		typeof(ExtremeAbilityButton)
			.GetField("<State>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(button, AbilityState.Activating);
		typeof(ExtremeAbilityButton)
			.GetField("<Timer>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(button, 3.2f);
		role.Button = button;

		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TextMeshPro> chargeText = new(IntPtr.Zero);
		chargeText.SetupGet(t => t.gameObject).Returns(go.Object);
		chargeText.SetupProperty(t => t.text);
		typeof(Traitor)
			.GetField("chargeTime", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, chargeText.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal("4", chargeText.Object.text);
		go.Verify(g => g.SetActive(true), Times.Once);
	}

	[Theory]
	[InlineData(Traitor.AbilityType.Admin, Traitor.AbilityType.Security)]
	[InlineData(Traitor.AbilityType.Security, Traitor.AbilityType.Vital)]
	[InlineData(Traitor.AbilityType.Vital, Traitor.AbilityType.Admin)]
	public void UpdateAbility_AndUpdateButtonSprite_CycleToExpectedModeAndSprite(
		Traitor.AbilityType startType,
		Traitor.AbilityType expectedNext)
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		Mock<Sprite> sAdmin = new(IntPtr.Zero);
		Mock<Sprite> sSec = new(IntPtr.Zero);
		Mock<Sprite> sVital = new(IntPtr.Zero);
		typeof(Traitor).GetField("adminSprite", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, sAdmin.Object);
		typeof(Traitor).GetField("securitySprite", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, sSec.Object);
		typeof(Traitor).GetField("vitalSprite", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, sVital.Object);
		role.Button = createBatteryButton(sAdmin.Object);
		FieldInfo nextField = typeof(Traitor).GetField("nextUseAbilityType", BindingFlags.NonPublic | BindingFlags.Instance)!;
		nextField.SetValue(role, startType);
		MethodInfo updateAbility = typeof(Traitor).GetMethod("updateAbility", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo updateSprite = typeof(Traitor).GetMethod("updateButtonSprite", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Sprite expectedSprite = expectedNext switch
		{
			Traitor.AbilityType.Security => sSec.Object,
			Traitor.AbilityType.Vital => sVital.Object,
			_ => sAdmin.Object,
		};

		// Act
		updateAbility.Invoke(role, null);
		updateSprite.Invoke(role, null);
		Traitor.AbilityType actualNext = (Traitor.AbilityType)nextField.GetValue(role)!;
		Sprite actualSprite = Assert.IsType<BatteryBehavior>(role.Button.Behavior).Graphic.Img;

		// Assert
		Assert.Equal(expectedNext, actualNext);
		Assert.Same(expectedSprite, actualSprite);
	}

	private void setupTraitorDescriptionMocks()
	{
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("intro:{0}");
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("full:{0}");
	}

	private static ExtremeAbilityButton createBatteryButton(Sprite sprite)
	{
		return new ExtremeAbilityButton(
			new BatteryBehavior("t", sprite, () => true, () => true),
			new RoleButtonActivator(),
			KeyCode.F);
	}

	private static Traitor createInitializedTraitor()
	{
		TraitorManager manager = new();
		manager.CreateRoleAllOption();
		Traitor role = Assert.IsType<Traitor>(manager.BaseRole);
		role.Initialize();
		return role;
	}

	private static void setMapBehaviour(MapBehaviour? map)
	{
		Mock<MockMapBehaviourget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(map!);
		MockMapBehaviourget_InstanceHelper.Instance = helper.Object;
	}

	private static void setMinigame(Minigame? minigame)
	{
		Mock<MockMinigameget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(minigame!);
		MockMinigameget_InstanceHelper.Instance = helper.Object;
	}
}
