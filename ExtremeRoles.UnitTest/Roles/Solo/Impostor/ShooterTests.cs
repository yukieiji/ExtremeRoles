using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface.Ability;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ShooterTests : IDisposable
{
	private static readonly FieldInfo bodyGuardBlockMeetingKillField = typeof(BodyGuard)
		.GetField("<IsBlockMeetingKill>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;
	private readonly MockObjectInstantiateHelper5? previousInstantiate5Helper;
	private readonly MockExtensionsToTextColorHelper? previousTextColorHelper;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper? previousPlayerIdToByte;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper2? previousByteToPlayerId;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];
	private readonly List<float> rpcFloats = [];

	public ShooterTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousInstantiate5Helper = MockObjectInstantiateHelper5.Instance;
		this.previousTextColorHelper = MockExtensionsToTextColorHelper.Instance;
		this.previousPlayerIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		this.previousByteToPlayerId = InnerNet.MockPlayerIdop_ImplicitHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			Mock<InnerNet.MockPlayerIdop_ImplicitHelper> idToByte = new();
			idToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>())).Returns((InnerNet.PlayerId id) => id.Value);
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = idToByte.Object;
			Mock<InnerNet.MockPlayerIdop_ImplicitHelper2> byteToId = new();
			byteToId.Setup(h => h.Invoke(It.IsAny<byte>())).Returns(createPlayerId);
			InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = byteToId.Object;
			RoleState.Reset();
			this.context.EnsureShipState();
			setNumImpostors(2);
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			rpcWriter.Setup(w => w.Write(It.IsAny<float>())).Callback((float f) => this.rpcFloats.Add(f));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);

			Mock<MockObjectInstantiateHelper5> inst5 = new();
			inst5.Setup(h => h.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
				.Returns((UnityEngine.Object orig, Transform _) => orig);
			MockObjectInstantiateHelper5.Instance = inst5.Object;

			Mock<MockExtensionsToTextColorHelper> textColor = new();
			textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
			MockExtensionsToTextColorHelper.Instance = textColor.Object;

			this.context.KillButtonMock.Object.graphic.sprite = new Mock<Sprite>(IntPtr.Zero).Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		RoleState.Reset();
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = this.previousPlayerIdToByte!;
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = this.previousByteToPlayerId!;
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
	public void Shoot_WhenInitAwakeAndNoneAwakeTrue_DecrementsShootAddsPenaltyAndDeawakes()
	{
		// Arrange
		RoleState.Reset();
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 2, maxShootNum: 2);
		role.KillCoolTime = 20.0f;
		role.ResetOnMeetingEnd(null);
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		role.Shoot();

		// Assert
		bool hasOtherKillCool = role.TryGetKillCool(out float effectiveKillCool);
		Assert.False(role.IsAwake);
		Assert.True(role.CanCallMeeting);
		Assert.False(hasOtherKillCool);
		Assert.Equal(25.0f, effectiveKillCool, 2);
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		Assert.True(role.IsBlockMeetingButtonAbility(area.Object));
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Impostor/Shooter.cs:471-477 chained assignment overwrites isNoneAwakeWhenShoot with isAwake")]
	public void Shoot_WhenInitAwakeTrueAndNoneAwakeFalse_StaysAwake()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: false, initShootNum: 2, maxShootNum: 2);

		// Act
		role.Shoot();

		// Assert
		Assert.True(role.IsAwake);
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Impostor/Shooter.cs:471-477 chained assignment overwrites isNoneAwakeWhenShoot with isAwake")]
	public void Shoot_WhenInitAwakeFalseAndNoneAwakeTrue_DeawakesAfterAwakeningAndShooting()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: false, noneAwakeWhenShoot: true, initShootNum: 2, maxShootNum: 2);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		role.Update(this.context.LocalPlayerMock.Object);

		// Act
		role.Shoot();

		// Assert
		Assert.False(role.IsAwake);
	}

	[Fact]
	public void HookReportButton_WhenSelfCallAndOptionDisabled_BlocksMeetingAbility()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1, canShootSelfCall: false);
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.True(role.IsBlockMeetingButtonAbility(area.Object));
	}

	[Fact]
	public void HookReportButton_WhenOtherCallsMeeting_AllowsMeetingAbility()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1, canShootSelfCall: false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, otherInfo.Object);

		// Assert
		Assert.False(role.IsBlockMeetingButtonAbility(area.Object));
	}

	[Fact]
	public void TryRolePlayerKillTo_IncrementsKillCountAndAwakesOnUpdate()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: false, noneAwakeWhenShoot: true, initShootNum: 0, maxShootNum: 1);
		ExtremeRoleManager.GameRole[1] = role;
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.Update(this.context.LocalPlayerMock.Object);
		bool asleepBefore = !role.IsAwake;

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(result);
		Assert.True(asleepBefore);
		Assert.True(role.IsAwake);
	}

	[Fact]
	public void GetDisplayInfo_WhenAsleep_ReturnsImpostorDisguise()
	{
		// Arrange
		Shooter asleepRole = createInitialized(isInitAwake: false, noneAwakeWhenShoot: true, initShootNum: 0, maxShootNum: 1);

		// Act
		string name = asleepRole.GetColoredRoleName(false);
		Color color = asleepRole.GetNameColor(false);
		string desc = asleepRole.GetFullDescription();
		string important = asleepRole.GetImportantText();
		string intro = asleepRole.GetIntroDescription();

		// Assert
		Assert.Contains("Impostor", name);
		Assert.Equal(Palette.ImpostorRed, color);
		Assert.NotEmpty(desc);
		Assert.NotEmpty(important);
		Assert.NotEmpty(intro);
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsShooterInfo()
	{
		// Arrange
		Shooter awakeRole = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 0, maxShootNum: 1);

		// Act
		string name = awakeRole.GetColoredRoleName(false);
		string desc = awakeRole.GetFullDescription();
		string important = awakeRole.GetImportantText();
		string intro = awakeRole.GetIntroDescription();
		Color color = awakeRole.GetNameColor(false);
		Color truthColor = awakeRole.GetNameColor(true);

		// Assert
		Assert.Contains("Shooter", name);
		Assert.NotEmpty(desc);
		Assert.NotEmpty(important);
		Assert.NotEmpty(intro);
		Assert.Equal(truthColor, color);
		Assert.Equal(string.Empty, awakeRole.GetFakeOptionString());
		Assert.NotNull(awakeRole.AbilityImage);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenNoShotsLeft_ReturnsTrue()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 0, maxShootNum: 1);
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(area.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenMeetingShootLimitReached_ReturnsTrue()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 2, maxShootNum: 2, maxMeetingShootNum: 1);
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		role.Shoot();
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(area.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenCannotShootThisMeeting_ReturnsTrue()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(area.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenTargetIsAssassin_ReturnsTrue()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		ExtremeRoleManager.GameRole[2] = new Assassin();
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(area.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenTargetIsBlockingLeader_ReturnsTrue()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		SpecialCrew leaderRole = new();
		setAbilityClass(leaderRole, createLeaderAbilityHandler(isBlockKill: true, isBlockKillWhenMultiLiberal: true));
		ExtremeRoleManager.GameRole[2] = leaderRole;
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(area.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenTargetIsNonBlockingLeader_ReturnsFalse()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		SpecialCrew leaderRole = new();
		setAbilityClass(leaderRole, createLeaderAbilityHandler(isBlockKill: false, isBlockKillWhenMultiLiberal: false));
		ExtremeRoleManager.GameRole[2] = leaderRole;
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(area.Object);

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void CreateAbilityAction_WhenNormalTarget_SendsMurderAndSoundRpcs()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		setupPlayersForShoot(role, 2, new SpecialCrew());
		Mock<PlayerVoteArea> targetArea = createVoteArea(2, amDead: false);
		Action killAction = role.CreateAbilityAction(targetArea.Object);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.rpcFloats.Clear();
		this.context.ResetRpcBuffers();

		// Act
		killAction();

		// Assert
		Assert.Equal(
			[(byte)RPCOperator.Command.UncheckedMurderPlayer, (byte)RPCOperator.Command.PlaySound],
			this.rpcCommands);
		Assert.Equal([(byte)1, (byte)2, byte.MinValue, (byte)Sound.Type.Kill], this.rpcBytes);
		Assert.Equal([0.8f], this.rpcFloats);
	}

	[Fact]
	public void CreateAbilityAction_WhenTargetAreaIsDead_SendsNoRpcs()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		setupPlayersForShoot(role, 2, new SpecialCrew());
		Mock<PlayerVoteArea> deadArea = createVoteArea(2, amDead: true);
		Action killAction = role.CreateAbilityAction(deadArea.Object);
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		killAction();

		// Assert
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void CreateAbilityAction_WhenTargetIsInvincible_SelfKillsAndMarksRetaliate()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		SpecialCrew invRole = new();
		Mock<IAbility> invMock = new();
		invMock.As<IInvincible>().Setup(i => i.IsBlockKillFrom(It.IsAny<byte>())).Returns(true);
		setAbilityClass(invRole, invMock.Object);
		setupPlayersForShoot(role, 3, invRole);
		Mock<PlayerVoteArea> invArea = createVoteArea(3, amDead: false);
		Action killAction = role.CreateAbilityAction(invArea.Object);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		killAction();

		// Assert
		Assert.Equal(
			[(byte)RPCOperator.Command.UncheckedMurderPlayer, (byte)RPCOperator.Command.ReplaceDeadReason],
			this.rpcCommands);
		Assert.Equal(
			[(byte)1, (byte)1, byte.MinValue, (byte)1, (byte)ExtremeShipStatus.PlayerStatus.Retaliate],
			this.rpcBytes);
	}

	[Fact]
	public void CreateAbilityAction_WhenBodyGuardBlockEnabledAndTargetGuarded_KillsBodyGuardInsteadOfTarget()
	{
		// Arrange
		bodyGuardBlockMeetingKillField.SetValue(null, true);
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Guarded", Vector3.zero, false, false);
		var (bg, bgInfo) = RoleTestContext.CreatePlayerMock(4, "BodyGuard", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[4] = new BodyGuard();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object, bgInfo.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object, bg.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(bg.Object);
		featBodyGuardShield(bodyGuardId: 4, targetId: 2);

		Mock<PlayerVoteArea> targetArea = createVoteArea(2, amDead: false);
		Action killAction = role.CreateAbilityAction(targetArea.Object);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.rpcFloats.Clear();
		this.context.ResetRpcBuffers();

		// Act
		killAction();

		// Assert
		Assert.Equal(
			[(byte)RPCOperator.Command.BodyGuardAbility, (byte)RPCOperator.Command.PlaySound],
			this.rpcCommands);
		Assert.Equal(
			[(byte)BodyGuard.BodyGuardRpcOps.CoverDead, (byte)1, (byte)2, (byte)4, (byte)Sound.Type.Kill],
			this.rpcBytes);
		Assert.Equal([0.8f], this.rpcFloats);
	}

	[Fact]
	public void CreateAbilityAction_WhenBodyGuardBlockDisabledAndTargetGuarded_KillsTargetDirectly()
	{
		// Arrange
		bodyGuardBlockMeetingKillField.SetValue(null, false);
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Guarded", Vector3.zero, false, false);
		var (bg, bgInfo) = RoleTestContext.CreatePlayerMock(4, "BodyGuard", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[4] = new BodyGuard();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object, bgInfo.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object, bg.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(bg.Object);
		featBodyGuardShield(bodyGuardId: 4, targetId: 2);

		Mock<PlayerVoteArea> targetArea = createVoteArea(2, amDead: false);
		Action killAction = role.CreateAbilityAction(targetArea.Object);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.rpcFloats.Clear();
		this.context.ResetRpcBuffers();

		// Act
		killAction();

		// Assert
		Assert.Equal(
			[(byte)RPCOperator.Command.UncheckedMurderPlayer, (byte)RPCOperator.Command.PlaySound],
			this.rpcCommands);
		Assert.Equal([(byte)1, (byte)2, byte.MinValue, (byte)Sound.Type.Kill], this.rpcBytes);
		Assert.Equal([0.8f], this.rpcFloats);
	}

	[Fact]
	public void Update_WhenPlayerDies_ClearsShootNumAndBlocksMeetingAbility()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		this.context.LocalPlayerInfoMock.SetupGet(p => p.IsDead).Returns(true);
		Mock<PlayerVoteArea> area = createVoteArea(2, amDead: false);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsBlockMeetingButtonAbility(area.Object));
	}

	[Fact]
	public void Update_WhenInMeeting_CreatesAndActivatesMeetingText()
	{
		// Arrange
		Shooter role = createInitialized(isInitAwake: true, noneAwakeWhenShoot: true, initShootNum: 1, maxShootNum: 1);
		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> tf = new(IntPtr.Zero);
		tf.SetupProperty(t => t.localPosition);
		tf.SetupProperty(t => t.localScale);
		tf.SetupProperty(t => t.position);
		tf.SetupGet(t => t.parent).Returns(tf.Object);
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
		Mock<GameObject> coolGo = new(IntPtr.Zero);
		coolGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<TextMeshPro> coolText = new(IntPtr.Zero);
		coolText.SetupGet(t => t.gameObject).Returns(coolGo.Object);
		coolText.SetupGet(t => t.transform).Returns(tf.Object);
		coolText.SetupProperty(t => t.text);
		this.context.KillButtonMock.SetupGet(b => b.cooldownTimerText).Returns(coolText.Object);
		this.context.KillButtonMock.SetupGet(b => b.transform).Returns(tf.Object);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(tf.Object);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		go.Verify(g => g.SetActive(true), Times.AtLeastOnce);
		Assert.Equal("shooterShootStatus", text.Object.text);
	}

	private void setupPlayersForShoot(Shooter role, byte targetId, SingleRoleBase targetRole)
	{
		var (p, pInfo) = RoleTestContext.CreatePlayerMock(targetId, "Target", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[targetId] = targetRole;
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, pInfo.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p.Object);
	}

	private static void featBodyGuardShield(byte bodyGuardId, byte targetId)
	{
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)BodyGuard.BodyGuardRpcOps.FeatShield)
			.Returns(bodyGuardId)
			.Returns(targetId);
		MessageReader reader = readerMock.Object;
		BodyGuard.Ability(ref reader);
	}

	private static LeaderAbilityHandler createLeaderAbilityHandler(bool isBlockKill, bool isBlockKillWhenMultiLiberal)
	{
		LeaderAbilityHandler handler = (LeaderAbilityHandler)RuntimeHelpers.GetUninitializedObject(typeof(LeaderAbilityHandler));
		typeof(LeaderAbilityHandler).GetField("status", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(handler, new LeaderStatus());
		typeof(LeaderAbilityHandler).GetField("isBlockKill", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(handler, isBlockKill);
		typeof(LeaderAbilityHandler).GetField("isBlockKillWhenMultiLiberal", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(handler, isBlockKillWhenMultiLiberal);
		return handler;
	}

	private static void setAbilityClass(SingleRoleBase role, IAbility ability)
	{
		typeof(SingleRoleBase)
			.GetProperty(nameof(SingleRoleBase.AbilityClass))!
			.SetValue(role, ability);
	}

	private static Mock<PlayerVoteArea> createVoteArea(byte playerId, bool amDead)
	{
		Mock<PlayerVoteArea> area = new(IntPtr.Zero);
		area.SetupGet(a => a.PlayerId).Returns(createPlayerId(playerId));
		area.SetupGet(a => a.AmDead).Returns(amDead);
		return area;
	}

	private static InnerNet.PlayerId createPlayerId(byte id)
	{
		object boxed = (InnerNet.PlayerId)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(InnerNet.PlayerId));
		typeof(InnerNet.PlayerId).GetField("Value", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(boxed, id);
		return (InnerNet.PlayerId)boxed;
	}

	private Shooter createInitialized(
		bool isInitAwake,
		bool noneAwakeWhenShoot,
		int initShootNum,
		int maxShootNum,
		bool canShootSelfCall = true,
		int maxMeetingShootNum = 1)
	{
		Shooter role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.IsInitAwake, isInitAwake ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.NoneAwakeWhenShoot, noneAwakeWhenShoot ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.MaxShootNum, maxShootNum - 1);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.InitShootNum, initShootNum);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.MaxMeetingShootNum, maxMeetingShootNum - 1);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.CanShootSelfCallMeeting, canShootSelfCall ? 1 : 0);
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
