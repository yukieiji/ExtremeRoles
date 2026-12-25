using System;
using System.Reflection;

using AmongUs.GameOptions;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface.Ability;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ShooterTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;
	private readonly MockObjectInstantiateHelper5? previousInstantiate5Helper;
	private readonly MockExtensionsToTextColorHelper? previousTextColorHelper;

	public ShooterTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousInstantiate5Helper = MockObjectInstantiateHelper5.Instance;
		this.previousTextColorHelper = MockExtensionsToTextColorHelper.Instance;
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		setNumImpostors(2);

		Mock<MockObjectInstantiateHelper5> inst5 = new();
		inst5.Setup(h => h.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns((UnityEngine.Object orig, Transform _) => orig);
		MockObjectInstantiateHelper5.Instance = inst5.Object;

		Mock<MockExtensionsToTextColorHelper> textColor = new();
		textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper.Instance = textColor.Object;

		this.context.KillButtonMock.Object.graphic.sprite = new Mock<Sprite>(IntPtr.Zero).Object;
	}

	public void Dispose()
	{
		MockExtensionsToTextColorHelper.Instance = this.previousTextColorHelper!;
		MockObjectInstantiateHelper5.Instance = this.previousInstantiate5Helper!;
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Shooter);
		Shooter role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Shooter.ShooterOption, bool>(Shooter.ShooterOption.IsInitAwake));
		Assert.Equal(1, role.Loader.GetValue<Shooter.ShooterOption, int>(Shooter.ShooterOption.AwakeKillNum));
		Assert.Equal(1, role.Loader.GetValue<Shooter.ShooterOption, int>(Shooter.ShooterOption.MaxShootNum));
		Assert.True(role.Loader.GetValue<Shooter.ShooterOption, bool>(Shooter.ShooterOption.NoneAwakeWhenShoot));
	}

	[Fact]
	public void Shoot_DecrementsShootNumAndDeawakesWhenConfigured()
	{
		// Arrange
		Shooter role = createInitialized(true, true);
		FieldInfo curShootField = typeof(Shooter).GetField("curShootNum", BindingFlags.NonPublic | BindingFlags.Instance)!;
		curShootField.SetValue(role, 2);

		// Act
		role.Shoot();

		// Assert
		Assert.Equal(1, (int)curShootField.GetValue(role)!);
		Assert.False(role.IsAwake);
		Assert.True(role.CanCallMeeting);
	}

	[Fact]
	public void HookReportButton_RespectsCanShootSelfCallMeetingOption()
	{
		// Arrange
		Shooter role = createInitialized(true, false);
		FieldInfo canShootField = typeof(Shooter).GetField("canShootThisMeeting", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo selfOptField = typeof(Shooter).GetField("canShootSelfCallMeeting", BindingFlags.NonPublic | BindingFlags.Instance)!;
		selfOptField.SetValue(role, false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);

		// Act (self call)
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);
		bool selfAllowed = (bool)canShootField.GetValue(role)!;

		// Act (other call)
		role.HookReportButton(this.context.LocalPlayerMock.Object, otherInfo.Object);
		bool otherAllowed = (bool)canShootField.GetValue(role)!;

		// Assert
		Assert.False(selfAllowed);
		Assert.True(otherAllowed);
	}

	[Fact]
	public void TryRolePlayerKillTo_IncrementsKillCount()
	{
		// Arrange
		Shooter role = createInitialized(false, false);
		FieldInfo killCountField = typeof(Shooter).GetField("curKillCount", BindingFlags.NonPublic | BindingFlags.Instance)!;
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(1, (int)killCountField.GetValue(role)!);
	}

	[Fact]
	public void GetDisplayInfo_RespectsAwakeState()
	{
		// Arrange
		Shooter asleepRole = createInitialized(false, false);
		Shooter awakeRole = createInitialized(true, false);

		// Act
		string asleepName = asleepRole.GetColoredRoleName(false);
		Color asleepColor = asleepRole.GetNameColor(false);
		string asleepDesc = asleepRole.GetFullDescription();
		string asleepImportant = asleepRole.GetImportantText();
		string asleepIntro = asleepRole.GetIntroDescription();
		string awakeName = awakeRole.GetColoredRoleName(false);
		string awakeDesc = awakeRole.GetFullDescription();
		string awakeImportant = awakeRole.GetImportantText();
		string awakeIntro = awakeRole.GetIntroDescription();
		Color awakeColor = awakeRole.GetNameColor(false);
		Color truthColor = asleepRole.GetNameColor(true);

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
		Assert.NotEmpty(asleepDesc);
		Assert.NotEmpty(asleepImportant);
		Assert.NotEmpty(asleepIntro);
		Assert.Contains("Shooter", awakeName);
		Assert.NotEmpty(awakeDesc);
		Assert.NotEmpty(awakeImportant);
		Assert.NotEmpty(awakeIntro);
		Assert.Equal(truthColor, awakeColor);
		Assert.Equal(string.Empty, awakeRole.GetFakeOptionString());
		Assert.NotNull(awakeRole.AbilityImage);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_AndCreateAbilityAction_CoverAllBranches()
	{
		// Arrange
		Shooter role = createInitialized(true, false);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.InitShootNum, 1);
		role.Initialize();
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);

		Mock<PlayerVoteArea> targetArea = new(IntPtr.Zero);
		targetArea.SetupGet(a => a.PlayerId).Returns((byte)2);
		targetArea.SetupGet(a => a.AmDead).Returns(false);

		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);

		// Act - normal allowed target
		bool blockedNormal = role.IsBlockMeetingButtonAbility(targetArea.Object);
		Action killAction = role.CreateAbilityAction(targetArea.Object);
		this.context.ResetRpcBuffers();
		killAction();

		// Act - dead area does nothing
		targetArea.SetupGet(a => a.AmDead).Returns(true);
		killAction();

		// Act - assassin blocked
		ExtremeRoleManager.GameRole[2] = new ExtremeRoles.Roles.Combination.Avalon.Assassin();
		bool blockedAssassin = role.IsBlockMeetingButtonAbility(targetArea.Object);

		// Act - invincible target retaliates
		SpecialCrew invRole = new();
		Mock<IAbility> invMock = new();
		invMock.As<IInvincible>().Setup(i => i.IsBlockKillFrom(It.IsAny<byte>())).Returns(true);
		typeof(ExtremeRoles.Roles.API.SingleRoleBase)
			.GetProperty(nameof(ExtremeRoles.Roles.API.SingleRoleBase.AbilityClass))!
			.SetValue(invRole, invMock.Object);
		ExtremeRoleManager.GameRole[3] = invRole;
		Mock<PlayerVoteArea> invArea = new(IntPtr.Zero);
		invArea.SetupGet(a => a.PlayerId).Returns((byte)3);
		invArea.SetupGet(a => a.AmDead).Returns(false);
		this.context.ResetRpcBuffers();
		role.CreateAbilityAction(invArea.Object)();

		// Assert
		Assert.False(blockedNormal);
		Assert.True(blockedAssassin);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void Update_AndMeetingResets_CoverAwakeChargeDeadAndMeetingBranches()
	{
		// Arrange
		Shooter role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.AwakeKillNum, 1);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.AwakeImpNum, 1);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.ShootChargeTime, 0);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.ShootKillNum, 0);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.MaxShootNum, 2);
		this.context.SetOptionSelection(role.Loader, ExtremeRoles.Roles.API.RoleCommonOption.HasOtherVision, 1);
		role.HasOtherKillRange = true;
		role.HasOtherKillCool = true;
		role.Initialize();

		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> tf = new(IntPtr.Zero);
		tf.SetupProperty(t => t.localPosition);
		tf.SetupProperty(t => t.localScale);
		tf.SetupProperty(t => t.position);
		Mock<TextMeshPro> text = new(IntPtr.Zero);
		text.SetupGet(t => t.gameObject).Returns(go.Object);
		text.SetupGet(t => t.transform).Returns(tf.Object);
		text.SetupProperty(t => t.alignment);
		text.SetupProperty(t => t.color);
		text.SetupProperty(t => t.enableWordWrapping);
		text.SetupProperty(t => t.text);
		Mock<TaskPanelBehaviour> panel = new(IntPtr.Zero);
		panel.SetupGet(p => p.taskText).Returns(text.Object);
		this.context.HudMock.SetupGet(h => h.TaskPanel).Returns(panel.Object);
		this.context.KillButtonMock.SetupGet(b => b.cooldownTimerText).Returns(text.Object);
		this.context.KillButtonMock.SetupGet(b => b.transform).Returns(tf.Object);
		tf.SetupGet(t => t.parent).Returns(tf.Object);

		// Act - asleep update does not awake yet
		role.Update(this.context.LocalPlayerMock.Object);
		bool asleepBeforeKill = !role.IsAwake;

		// Act - kill then update awakes & charges & creates text
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, p2.Object);
		role.Update(this.context.LocalPlayerMock.Object);
		bool awakeAfterKill = role.IsAwake;
		FieldInfo timerField = typeof(Shooter).GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;
		timerField.SetValue(role, 0.0f);
		role.Update(this.context.LocalPlayerMock.Object);

		// Act - meeting UI & resets
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(tf.Object);
		this.context.SetMeetingHud(meeting.Object);
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Act - dead clears shoot state
		this.context.LocalPlayerInfoMock.SetupGet(p => p.IsDead).Returns(true);
		role.Update(this.context.LocalPlayerMock.Object);
		FieldInfo curShootField = typeof(Shooter).GetField("curShootNum", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Assert
		Assert.True(asleepBeforeKill);
		Assert.True(awakeAfterKill);
		Assert.Equal(0, (int)curShootField.GetValue(role)!);
	}

	private Shooter createInitialized(bool isInitAwake, bool noneAwakeWhenShoot)
	{
		Shooter role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.IsInitAwake, isInitAwake ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.NoneAwakeWhenShoot, noneAwakeWhenShoot ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static void setNumImpostors(int numImpostors)
	{
		Mock<IGameOptions> optsMock = new(IntPtr.Zero);
		optsMock.Setup(o => o.GetInt(Int32OptionNames.NumImpostors)).Returns(numImpostors);
		Mock<GameOptionsManager> mgrMock = new(IntPtr.Zero);
		mgrMock.SetupGet(m => m.CurrentGameOptions).Returns(optsMock.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(mgrMock.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = helper.Object;
	}
}
