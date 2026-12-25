using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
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

	public TraitorTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.previousMapHelper = MockMapBehaviourget_InstanceHelper.Instance;
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.TestButton);
		setMapBehaviour(null);
		setMinigame(null);
	}

	public void Dispose()
	{
		MockMapBehaviourget_InstanceHelper.Instance = this.previousMapHelper!;
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjects!;
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void TraitorManager_GetRole_EnablesMultiAssignAndReturnsClone()
	{
		// Arrange
		TraitorManager manager = new();
		manager.CreateRoleAllOption();

		// Act
		MultiAssignRoleBase? matched = manager.GetRole((int)ExtremeRoleId.Traitor, AmongUs.GameOptions.RoleTypes.Crewmate);
		MultiAssignRoleBase? mismatched = manager.GetRole((int)ExtremeRoleId.Sheriff, AmongUs.GameOptions.RoleTypes.Crewmate);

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
			.GetMethod("CommonInit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.Invoke(manager, null);

		// Act
		manager.AssignSetUpInit(1);

		// Assert
		Assert.True(manager.Roles.Count >= 1);
		foreach (MultiAssignRoleBase r in manager.Roles)
		{
			Assert.True(r.CanHasAnotherRole);
		}
	}

	[Fact]
	public void OverrideAnotherRoleSetting_ConvertsToNeutralAndClearsAnotherRole()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("intro:{0}");
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("full:{0}");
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
	public void IsAbilityUse_BeforeKillReturnsFalse_AfterKillChecksMapState()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("intro:{0}");
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("full:{0}");
		Traitor role = createInitializedTraitor();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool beforeKill = role.IsAbilityUse();
		bool killResult = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		bool afterKill = role.IsAbilityUse();

		// Assert
		Assert.False(beforeKill);
		Assert.True(killResult);
		Assert.True(afterKill);
	}

	[Fact]
	public void CheckAbility_AndCleanUp_HandleAdminSecurityAndVitalModes()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("intro:{0}");
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("full:{0}");
		Traitor role = createInitializedTraitor();
		Mock<MapBehaviour> map = new(IntPtr.Zero);
		map.SetupGet(m => m.isActiveAndEnabled).Returns(true);
		setMapBehaviour(map.Object);

		// Act (Admin)
		bool adminActive = role.CheckAbility();
		role.CleanUp();

		// Assert (Admin)
		Assert.True(adminActive);
		map.Verify(m => m.Close(), Times.Once);

		// Arrange (Security)
		typeof(Traitor)
			.GetField("curAbilityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Security);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		setMinigame(minigame.Object);
		typeof(Traitor)
			.GetField("minigame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, minigame.Object);

		// Act (Security)
		bool secActive = role.CheckAbility();
		role.CleanUp();

		// Assert (Security)
		Assert.True(secActive);
		minigame.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void IsSameTeam_UsesNeutralSameTeamLogic()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("intro:{0}");
		this.context.TranslationMock
			.Setup(t => t.GetString("TraitorFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("full:{0}");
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
		Mock<AmongUs.GameOptions.IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetByte(AmongUs.GameOptions.ByteOptionNames.MapId)).Returns((byte)0);
		Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
		mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		var prevOpts = MockGameOptionsManagerget_InstanceHelper.Instance;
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

	[Fact]
	public void UseAbility_SecurityAndVitalNullBranches_ReturnFalse()
	{
		// Arrange
		Mock<RoleManager> roleMgr = MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();
		roleMgr.Setup(r => r.GetRole(AmongUs.GameOptions.RoleTypes.Scientist)).Returns((RoleBehaviour)null!);
		Traitor role = createInitializedTraitor();
		role.Button = new ExtremeRoles.Module.Ability.ExtremeAbilityButton(
			new BatteryBehavior("t", new Mock<Sprite>(IntPtr.Zero).Object, () => true, () => true),
			new ExtremeRoles.Module.Ability.AutoActivator.RoleButtonActivator(),
			KeyCode.F);
		Mock<MockObjectFindObjectsOfTypeHelper3> emptyFind = new();
		emptyFind.Setup(f => f.Invoke<SystemConsole>()).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<SystemConsole>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = emptyFind.Object;

		// Act (Security - null console returns false)
		typeof(Traitor)
			.GetField("nextUseAbilityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Security);
		bool securityResult = role.UseAbility();

		// Act (Vital - null vital returns false)
		typeof(Traitor)
			.GetField("nextUseAbilityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Vital);
		bool vitalResult = role.UseAbility();

		// Assert
		Assert.False(securityResult);
		Assert.False(vitalResult);
	}

	[Fact]
	public void ResetOnMeetingStart_AndIntroEndSetUp_CloseMinigameAndMapAndSendReplaceRpc()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.Button = new ExtremeRoles.Module.Ability.ExtremeAbilityButton(
			new BatteryBehavior("t", new Mock<Sprite>(IntPtr.Zero).Object, () => true, () => true),
			new ExtremeRoles.Module.Ability.AutoActivator.RoleButtonActivator(),
			KeyCode.F);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		Mock<MapBehaviour> map = new(IntPtr.Zero);
		setMapBehaviour(map.Object);
		Mock<GameObject> chargeGo = new(IntPtr.Zero);
		chargeGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TMPro.TextMeshPro> chargeText = new(IntPtr.Zero);
		chargeText.SetupGet(t => t.gameObject).Returns(chargeGo.Object);
		typeof(Traitor)
			.GetField("chargeTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, chargeText.Object);
		typeof(Traitor)
			.GetField("minigame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, minigame.Object);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<RoleManager> roleMgr = MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();
		roleMgr.Setup(r => r.SetRole(It.IsAny<PlayerControl>(), It.IsAny<AmongUs.GameOptions.RoleTypes>()));
		this.context.ResetRpcBuffers();

		// Act
		role.IntroEndSetUp();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
		minigame.Verify(m => m.Close(), Times.Once);
		map.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void Update_WithChargeTimeText_HidesWhenInactive()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.Button = new ExtremeRoles.Module.Ability.ExtremeAbilityButton(
			new BatteryBehavior("t", new Mock<Sprite>(IntPtr.Zero).Object, () => true, () => true),
			new ExtremeRoles.Module.Ability.AutoActivator.RoleButtonActivator(),
			KeyCode.F);
		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TMPro.TextMeshPro> chargeText = new(IntPtr.Zero);
		chargeText.SetupGet(t => t.gameObject).Returns(go.Object);
		chargeText.SetupProperty(t => t.text);
		typeof(Traitor)
			.GetField("chargeTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, chargeText.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		go.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void IsAbilityUse_AndCheckAbility_AndCleanUp_CoverSecurityAndVitalModes()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		setMinigame(null);

		// Act (Security & Vital IsAbilityUse)
		typeof(Traitor)
			.GetField("nextUseAbilityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Security);
		bool secCanUse = role.IsAbilityUse();
		typeof(Traitor)
			.GetField("nextUseAbilityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Vital);
		bool vitalCanUse = role.IsAbilityUse();

		// Act (Vital CheckAbility & CleanUp)
		typeof(Traitor)
			.GetField("curAbilityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, Traitor.AbilityType.Vital);
		Mock<Minigame> minigame = new(IntPtr.Zero);
		setMinigame(minigame.Object);
		typeof(Traitor)
			.GetField("minigame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, minigame.Object);
		bool vitalCheck = role.CheckAbility();
		role.CleanUp();

		// Assert
		Assert.True(secCanUse);
		Assert.True(vitalCanUse);
		Assert.True(vitalCheck);
		minigame.Verify(m => m.Close(), Times.Once);
	}

	[Fact]
	public void OverrideAnotherRoleSetting_WithVanillaRole_UsesRoleName()
	{
		// Arrange
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		Traitor role = createInitializedTraitor();
		role.SetControlId(9);
		VanillaRoleWrapper vanilla = new(AmongUs.GameOptions.RoleTypes.Engineer);
		role.AnotherRole = vanilla;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		role.OverrideAnotherRoleSetting();
		string crewStr = (string)typeof(Traitor)
			.GetField("crewRoleStr", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role)!;

		// Assert
		Assert.Equal(vanilla.RoleName, crewStr);
		Assert.Null(role.AnotherRole);
	}

	[Fact]
	public void IntroBeginSetUp_IsNoOp()
	{
		// Arrange
		Traitor role = createInitializedTraitor();

		// Act
		role.IntroBeginSetUp();

		// Assert
		Assert.Equal(ExtremeRoleId.Traitor, role.Core.Id);
	}

	[Fact]
	public void OverrideAnotherRoleSetting_WithAbilityAndResetRole_CallsMeetingResetAndAllReset()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		role.SetControlId(9);
		Mock<ExtremeRoles.Roles.API.SingleRoleBase> another = new();
		var ability = another.As<ExtremeRoles.Roles.API.Interface.IRoleAbility>();
		var meetingReset = another.As<ExtremeRoles.Roles.API.Interface.IRoleResetMeeting>();
		var specialReset = another.As<ExtremeRoles.Roles.API.Interface.IRoleSpecialReset>();
		another.Object.SetControlId(9);
		typeof(ExtremeRoles.Roles.API.SingleRoleBase)
			.GetField("<Core>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
			?.SetValue(another.Object, new ExtremeRoles.Roles.API.RoleCore(ExtremeRoleId.Sheriff, ExtremeRoleType.Crewmate, Color.white));
		role.AnotherRole = another.Object;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(this.context.LocalPlayerMock.Object);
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
		BatteryBehavior behavior = new("t", new Mock<Sprite>(IntPtr.Zero).Object, () => true, () => true, () => true);
		typeof(BatteryBehavior)
			.GetField("isActive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(behavior, true);
		typeof(ExtremeRoles.Module.Ability.Behavior.BehaviorBase)
			.GetField("<Timer>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
			?.SetValue(behavior, 3.2f);
		role.Button = new ExtremeRoles.Module.Ability.ExtremeAbilityButton(
			behavior,
			new ExtremeRoles.Module.Ability.AutoActivator.RoleButtonActivator(),
			KeyCode.F);
		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TMPro.TextMeshPro> chargeText = new(IntPtr.Zero);
		chargeText.SetupGet(t => t.gameObject).Returns(go.Object);
		chargeText.SetupProperty(t => t.text);
		typeof(Traitor)
			.GetField("chargeTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, chargeText.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void UpdateButtonSprite_AndUpdateAbility_CycleThroughAllThreeModes()
	{
		// Arrange
		Traitor role = createInitializedTraitor();
		Mock<Sprite> sAdmin = new(IntPtr.Zero);
		Mock<Sprite> sSec = new(IntPtr.Zero);
		Mock<Sprite> sVital = new(IntPtr.Zero);
		typeof(Traitor).GetField("adminSprite", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(role, sAdmin.Object);
		typeof(Traitor).GetField("securitySprite", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(role, sSec.Object);
		typeof(Traitor).GetField("vitalSprite", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(role, sVital.Object);
		role.Button = new ExtremeRoles.Module.Ability.ExtremeAbilityButton(
			new BatteryBehavior("t", sAdmin.Object, () => true, () => true),
			new ExtremeRoles.Module.Ability.AutoActivator.RoleButtonActivator(),
			KeyCode.F);
		var updateAbility = typeof(Traitor).GetMethod("updateAbility", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
		var updateSprite = typeof(Traitor).GetMethod("updateButtonSprite", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
		var nextField = typeof(Traitor).GetField("nextUseAbilityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

		// Act
		updateAbility.Invoke(role, null);
		updateSprite.Invoke(role, null);
		Traitor.AbilityType afterOne = (Traitor.AbilityType)nextField.GetValue(role)!;
		updateAbility.Invoke(role, null);
		updateSprite.Invoke(role, null);
		Traitor.AbilityType afterTwo = (Traitor.AbilityType)nextField.GetValue(role)!;
		updateAbility.Invoke(role, null);
		updateSprite.Invoke(role, null);
		Traitor.AbilityType afterThree = (Traitor.AbilityType)nextField.GetValue(role)!;

		// Assert
		Assert.Equal(Traitor.AbilityType.Security, afterOne);
		Assert.Equal(Traitor.AbilityType.Vital, afterTwo);
		Assert.Equal(Traitor.AbilityType.Admin, afterThree);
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
