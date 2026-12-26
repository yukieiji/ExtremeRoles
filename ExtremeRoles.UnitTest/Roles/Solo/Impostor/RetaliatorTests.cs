using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Impostor.Retaliator;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class RetaliatorTests : IDisposable
{
	private sealed class TestLiberalRole : SingleRoleBase
	{
		public TestLiberalRole() : base(RoleArgs.BuildLiberalDove(ExtremeRoleId.Dove))
		{
		}

		protected override void CreateSpecificOption(ExtremeRoles.Module.CustomOption.Factory.AutoParentSetOptionCategoryFactory factory)
		{
		}

		protected override void RoleSpecificInit()
		{
		}
	}

	private readonly RoleTestContext context;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper? previousIdToByte;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper2? previousByteToId;
	private readonly MockExtensionsToTextColorHelper? previousTextColor;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];

	public RetaliatorTests()
	{
		this.previousIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		this.previousByteToId = InnerNet.MockPlayerIdop_ImplicitHelper2.Instance;
		this.previousTextColor = MockExtensionsToTextColorHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedSprite(ObjectPath.FencerCounter);
			this.context.SetLobbyMode(false);
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);

			FieldInfo idValField = typeof(InnerNet.PlayerId).GetField("Value")!;
			Mock<InnerNet.MockPlayerIdop_ImplicitHelper> idToByte = new();
			idToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>())).Returns((InnerNet.PlayerId id) => (byte)idValField.GetValue(id)!);
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = idToByte.Object;
			Mock<InnerNet.MockPlayerIdop_ImplicitHelper2> byteToId = new();
			byteToId.Setup(h => h.Invoke(It.IsAny<byte>())).Returns((byte v) =>
			{
				object boxed = default(InnerNet.PlayerId);
				idValField.SetValue(boxed, v);
				return (InnerNet.PlayerId)boxed;
			});
			InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = byteToId.Object;

			Mock<MockExtensionsToTextColorHelper> textColor = new();
			textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
			MockExtensionsToTextColorHelper.Instance = textColor.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockExtensionsToTextColorHelper.Instance = this.previousTextColor!;
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = this.previousByteToId!;
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = this.previousIdToByte!;
		this.context.Dispose();
	}

	[Fact]
	public void StatusModel_TargetPlayer_DecrementsUsesAndIncrementsMeetingCount()
	{
		// Arrange
		RetaliatorStatusModel status = new(0, 3, 2, RetaliatorTargetTeam.CrewmateOnly, true);

		// Act
		status.TargetPlayer(2);

		// Assert
		Assert.Equal(2, status.RemainingAbilityUses);
		Assert.Equal(1, status.CurrentMeetingTargetCount);
		Assert.True(status.IsTargeted(2));
	}

	[Fact]
	public void StatusModel_ClearTargets_ClearsTargetsWithoutChangingUses()
	{
		// Arrange
		RetaliatorStatusModel status = new(0, 3, 2, RetaliatorTargetTeam.CrewmateOnly, true);
		status.TargetPlayer(2);
		status.TargetPlayer(3);

		// Act
		status.ClearTargets();

		// Assert
		Assert.Empty(status.TargetedPlayerIds);
		Assert.False(status.IsTargeted(2));
		Assert.False(status.IsTargeted(3));
		Assert.Equal(1, status.RemainingAbilityUses);
		Assert.Equal(0, status.CurrentMeetingTargetCount);
	}

	[Fact]
	public void RetaliatorRole_TryRolePlayerKillTo_WhenPreAwake_DecrementsCountUntilAwake()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 2);
		RetaliatorStatusModel status = Assert.IsType<RetaliatorStatusModel>(role.Status);
		var (target, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, target.Object);
		bool awakeAfterFirst = status.IsAwake;
		int countAfterFirst = status.AwakeKillCount;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, target.Object);

		// Assert
		Assert.False(awakeAfterFirst);
		Assert.Equal(1, countAfterFirst);
		Assert.Equal(0, status.AwakeKillCount);
		Assert.True(status.IsAwake);
	}

	[Theory]
	[InlineData(RetaliatorTargetTeam.AllImpostorOther, "Crew")]
	[InlineData(RetaliatorTargetTeam.AllImpostorOther, "Neutral")]
	[InlineData(RetaliatorTargetTeam.AllImpostorOther, "Liberal")]
	[InlineData(RetaliatorTargetTeam.CrewmateOnly, "Crew")]
	[InlineData(RetaliatorTargetTeam.NeutralOnly, "Neutral")]
	[InlineData(RetaliatorTargetTeam.LiberalOnly, "Liberal")]
	[InlineData(RetaliatorTargetTeam.BothCrewAndNeutral, "Crew")]
	[InlineData(RetaliatorTargetTeam.BothCrewAndNeutral, "Neutral")]
	[InlineData(RetaliatorTargetTeam.BothCrewAndLiberal, "Crew")]
	[InlineData(RetaliatorTargetTeam.BothCrewAndLiberal, "Liberal")]
	[InlineData(RetaliatorTargetTeam.BothLiberalAndNeutral, "Liberal")]
	[InlineData(RetaliatorTargetTeam.BothLiberalAndNeutral, "Neutral")]
	public void AbilityHandler_TryKilledFrom_WhenMatchingTeam_BlocksKillAndRetaliates(
		RetaliatorTargetTeam teamMode,
		string attackerTeam)
	{
		// Arrange
		RetaliatorStatusModel status = new(0, 3, 1, teamMode, true);
		status.TargetPlayer(2);
		RetaliatorAbilityHandler handler = new(status);

		ExtremeRoleManager.GameRole[2] = createRoleForTeam(attackerTeam);
		var (attacker, _) = RoleTestContext.CreatePlayerMock(2, "Attacker", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(attacker.Object);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool killAllowed = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, attacker.Object);

		// Assert
		Assert.False(killAllowed);
		Assert.Equal(
			[(byte)RPCOperator.Command.UncheckedMurderPlayer, (byte)RPCOperator.Command.ReplaceDeadReason],
			this.rpcCommands);
		Assert.Equal(
			[(byte)2, (byte)2, byte.MaxValue, (byte)2, (byte)ExtremeShipStatus.PlayerStatus.Retaliate],
			this.rpcBytes);
	}

	[Theory]
	[InlineData(RetaliatorTargetTeam.AllImpostorOther, "Impostor")]
	[InlineData(RetaliatorTargetTeam.CrewmateOnly, "Neutral")]
	[InlineData(RetaliatorTargetTeam.CrewmateOnly, "Impostor")]
	[InlineData(RetaliatorTargetTeam.NeutralOnly, "Crew")]
	[InlineData(RetaliatorTargetTeam.LiberalOnly, "Crew")]
	[InlineData(RetaliatorTargetTeam.BothCrewAndNeutral, "Liberal")]
	[InlineData(RetaliatorTargetTeam.BothCrewAndLiberal, "Neutral")]
	[InlineData(RetaliatorTargetTeam.BothLiberalAndNeutral, "Crew")]
	public void AbilityHandler_TryKilledFrom_WhenNonMatchingTeam_AllowsKillAndSendsNoRpc(
		RetaliatorTargetTeam teamMode,
		string attackerTeam)
	{
		// Arrange
		RetaliatorStatusModel status = new(0, 3, 1, teamMode, true);
		status.TargetPlayer(2);
		RetaliatorAbilityHandler handler = new(status);

		ExtremeRoleManager.GameRole[2] = createRoleForTeam(attackerTeam);
		var (attacker, _) = RoleTestContext.CreatePlayerMock(2, "Attacker", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(attacker.Object);
		this.rpcCommands.Clear();

		// Act
		bool killAllowed = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, attacker.Object);

		// Assert
		Assert.True(killAllowed);
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void AbilityHandler_TryKilledFrom_WhenAttackerNotTargeted_AllowsKill()
	{
		// Arrange
		RetaliatorStatusModel status = new(0, 3, 2, RetaliatorTargetTeam.CrewmateOnly, true);
		status.TargetPlayer(3);
		RetaliatorAbilityHandler handler = new(status);
		ExtremeRoleManager.GameRole[2] = createRoleForTeam("Crew");
		var (attacker, _) = RoleTestContext.CreatePlayerMock(2, "Attacker", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(attacker.Object);
		this.rpcCommands.Clear();

		// Act
		bool killAllowed = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, attacker.Object);

		// Assert
		Assert.True(killAllowed);
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void AbilityHandler_TryKilledFrom_WithMultipleTargets_RetaliatesTargetedAttacker()
	{
		// Arrange
		RetaliatorStatusModel status = new(0, 3, 2, RetaliatorTargetTeam.CrewmateOnly, true);
		status.TargetPlayer(2);
		status.TargetPlayer(3);
		RetaliatorAbilityHandler handler = new(status);
		ExtremeRoleManager.GameRole[3] = createRoleForTeam("Crew");
		var (attacker, _) = RoleTestContext.CreatePlayerMock(3, "Attacker3", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(attacker.Object);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool killAllowed = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, attacker.Object);

		// Assert
		Assert.False(killAllowed);
		Assert.Equal(
			[(byte)RPCOperator.Command.UncheckedMurderPlayer, (byte)RPCOperator.Command.ReplaceDeadReason],
			this.rpcCommands);
		Assert.Equal(
			[(byte)3, (byte)3, byte.MaxValue, (byte)3, (byte)ExtremeShipStatus.PlayerStatus.Retaliate],
			this.rpcBytes);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenAsleep_ReturnsTrue()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 1);
		Mock<PlayerVoteArea> area = createVoteArea(2);

		// Act
		bool isBlocked = role.IsBlockMeetingButtonAbility(area.Object);

		// Assert
		Assert.True(isBlocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenAwakeAndValidTarget_ReturnsFalse()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);
		Mock<PlayerVoteArea> area = createVoteArea(2);

		// Act
		bool isBlocked = role.IsBlockMeetingButtonAbility(area.Object);

		// Assert
		Assert.False(isBlocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenTargetingSelf_ReturnsTrue()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);
		Mock<PlayerVoteArea> selfArea = createVoteArea(1);

		// Act
		bool isBlocked = role.IsBlockMeetingButtonAbility(selfArea.Object);

		// Assert
		Assert.True(isBlocked);
	}

	[Fact]
	public void CreateAbilityAction_SendsRetaliatorAbilityRpcAndTargetsPlayer()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);
		Mock<PlayerVoteArea> area = createVoteArea(2);
		Action retaliate = role.CreateAbilityAction(area.Object);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		retaliate();

		// Assert
		RetaliatorStatusModel status = Assert.IsType<RetaliatorStatusModel>(role.Status);
		Assert.True(status.IsTargeted(2));
		Assert.True(role.IsBlockMeetingButtonAbility(area.Object));
		Assert.Equal([(byte)RPCOperator.Command.RetaliatorAbility], this.rpcCommands);
		Assert.Equal([(byte)1, (byte)2], this.rpcBytes);
	}

	[Fact]
	public void GetRolePlayerNameTag_ReturnsSquareOnlyForTargetedPlayer()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);
		role.TargetPlayer(2);
		Sheriff crewmateRole = new();

		// Act
		string targetedTag = role.GetRolePlayerNameTag(crewmateRole, 2);
		string untargetedTag = role.GetRolePlayerNameTag(crewmateRole, 3);

		// Assert
		Assert.Contains("■", targetedTag);
		Assert.DoesNotContain("■", untargetedTag);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenNotifyEnabled_SendsMeetingReporterRpcAndClearsTargets()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0, notifyTarget: true);
		role.TargetPlayer(2);
		this.rpcCommands.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		RetaliatorStatusModel status = Assert.IsType<RetaliatorStatusModel>(role.Status);
		Assert.Empty(status.TargetedPlayerIds);
		Assert.Contains((byte)RPCOperator.Command.MeetingReporterRpc, this.rpcCommands);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenNotifyDisabled_SendsNoRpcAndClearsTargets()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0, notifyTarget: false);
		role.TargetPlayer(2);
		this.rpcCommands.Clear();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		RetaliatorStatusModel status = Assert.IsType<RetaliatorStatusModel>(role.Status);
		Assert.Empty(status.TargetedPlayerIds);
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void ExiledAction_ClearsTargets()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);
		role.TargetPlayer(2);
		RetaliatorStatusModel status = Assert.IsType<RetaliatorStatusModel>(role.Status);

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(status.TargetedPlayerIds);
		Assert.False(status.IsTargeted(2));
	}

	[Fact]
	public void RolePlayerKilledAction_ClearsTargets()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);
		role.TargetPlayer(2);
		RetaliatorStatusModel status = Assert.IsType<RetaliatorStatusModel>(role.Status);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.Empty(status.TargetedPlayerIds);
		Assert.False(status.IsTargeted(2));
	}

	[Fact]
	public void AllReset_ClearsTargets()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);
		role.TargetPlayer(2);
		RetaliatorStatusModel status = Assert.IsType<RetaliatorStatusModel>(role.Status);

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(status.TargetedPlayerIds);
		Assert.False(status.IsTargeted(2));
	}

	[Fact]
	public void GetDisplayInfo_WhenAsleep_ReturnsImpostorDisguise()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 1);

		// Act
		string name = role.GetColoredRoleName(false);
		string desc = role.GetFullDescription();
		string imp = role.GetImportantText();
		string intro = role.GetIntroDescription();
		Color color = role.GetNameColor(false);

		// Assert
		Assert.Contains("Impostor", name);
		Assert.NotEmpty(desc);
		Assert.NotEmpty(imp);
		Assert.NotEmpty(intro);
		Assert.Equal(Palette.ImpostorRed, color);
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsRetaliatorInfo()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);

		// Act
		string name = role.GetColoredRoleName(false);
		string desc = role.GetFullDescription();
		string imp = role.GetImportantText();
		string intro = role.GetIntroDescription();
		Color color = role.GetNameColor(false);
		Color truthColor = role.GetNameColor(true);

		// Assert
		Assert.Contains("Retaliator", name);
		Assert.Contains("Retaliator", desc);
		Assert.NotEmpty(imp);
		Assert.NotEmpty(intro);
		Assert.Equal(truthColor, color);
		Assert.Equal(string.Empty, role.GetFakeOptionString());
		Assert.NotNull(role.AbilityImage);
	}

	[Fact]
	public void Update_ShowsMeetingTextInMeetingAndHidesOutside()
	{
		// Arrange
		RetaliatorRole role = createInitializedRole(awakeKillCount: 0);
		Mock<GameObject> go = new(IntPtr.Zero);
		go.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> tf = new(IntPtr.Zero);
		tf.SetupProperty(t => t.position);
		tf.SetupProperty(t => t.localPosition);
		tf.SetupProperty(t => t.localScale);
		Mock<TextMeshPro> text = new(IntPtr.Zero);
		text.SetupGet(t => t.gameObject).Returns(go.Object);
		text.SetupGet(t => t.transform).Returns(tf.Object);
		text.SetupProperty(t => t.alignment);
		text.SetupProperty(t => t.color);
		text.SetupProperty(t => t.text);
		Mock<TaskPanelBehaviour> panel = new(IntPtr.Zero);
		panel.SetupGet(p => p.taskText).Returns(text.Object);
		this.context.HudMock.SetupGet(h => h.TaskPanel).Returns(panel.Object);
		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(tf.Object);
		this.context.SetMeetingHud(meeting.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		this.context.SetMeetingHud(null);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		go.Verify(g => g.SetActive(true), Times.Once);
		go.Verify(g => g.SetActive(false), Times.AtLeastOnce);
	}

	[Fact]
	public void RetaliatorTargetReportSerializer_PropertiesAndToString_WorkCorrectly()
	{
		// Arrange
		RetaliatorRole.RetaliatorTargetReportSerializer serializer = new();

		// Act
		string text = serializer.ToString();

		// Assert
		Assert.Equal(StringSerializerType.RetaliatorTargetNotification, serializer.Type);
		Assert.True(serializer.IsRpc);
		Assert.Equal("RetaliatorTargetedNotification", text);
	}

	private RetaliatorRole createInitializedRole(int awakeKillCount, bool notifyTarget = true)
	{
		RetaliatorRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, RetaliatorRole.RetaliatorOption.AwakeKillCount, awakeKillCount);
		this.context.SetOptionSelection(role.Loader, RetaliatorRole.RetaliatorOption.NotifyTargetNextMeeting, notifyTarget ? 1 : 0);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		return role;
	}

	private static Mock<PlayerVoteArea> createVoteArea(byte playerId)
	{
		Mock<PlayerVoteArea> area = new(IntPtr.Zero);
		area.SetupGet(a => a.PlayerId).Returns(playerId);
		return area;
	}

	private static SingleRoleBase createRoleForTeam(string team)
	{
		return team switch
		{
			"Crew" => new Sheriff(),
			"Neutral" => new Alice(),
			"Liberal" => new TestLiberalRole(),
			"Impostor" => new YoYo(),
			_ => throw new ArgumentOutOfRangeException(nameof(team), team, "Unsupported team"),
		};
	}
}
