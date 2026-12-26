using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Liberal;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MastermindTests : IDisposable
{
	private static readonly FieldInfo playerIdValueField = typeof(InnerNet.PlayerId).GetField("Value")!;

	private static readonly FieldInfo playerIconsField = typeof(Mastermind)
		.GetField("playerIcons", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo gridField = typeof(Mastermind)
		.GetField("grid", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper? prevPlayerIdToByte;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper2? prevByteToPlayerId;
	private readonly MockTimeget_deltaTimeHelper? prevTimeDeltaHelper;
	private readonly MockDestroyableSingletonget_InstanceHelper<MeetingHud>? prevDestroyableMeetingHelper;

	public MastermindTests()
	{
		this.prevPlayerIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		this.prevByteToPlayerId = InnerNet.MockPlayerIdop_ImplicitHelper2.Instance;
		this.prevTimeDeltaHelper = MockTimeget_deltaTimeHelper.Instance;
		this.prevDestroyableMeetingHelper = MockDestroyableSingletonget_InstanceHelper<MeetingHud>.Instance;

		this.context = new RoleTestContext();
		try
		{
			MockSetupHelper.SetupPlayerVoteAreaMocks();
			this.context.EnsureShipState();
			this.context.SetLobbyMode(true);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);

			Mock<InnerNet.MockPlayerIdop_ImplicitHelper> mockPlayerIdToByte = new();
			mockPlayerIdToByte
				.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>()))
				.Returns((InnerNet.PlayerId id) => id.Value);
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = mockPlayerIdToByte.Object;

			Mock<InnerNet.MockPlayerIdop_ImplicitHelper2> mockByteToPlayerId = new();
			mockByteToPlayerId
				.Setup(h => h.Invoke(It.IsAny<byte>()))
				.Returns(createPlayerId);
			InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = mockByteToPlayerId.Object;

			Mock<MockDestroyableSingletonget_InstanceHelper<MeetingHud>> mockDestroyableMeeting = new();
			mockDestroyableMeeting.Setup(x => x.Invoke()).Returns((MeetingHud)null!);
			MockDestroyableSingletonget_InstanceHelper<MeetingHud>.Instance = mockDestroyableMeeting.Object;

			Mock<MockTimeget_deltaTimeHelper> mockTimeHelper = new();
			mockTimeHelper.Setup(x => x.Invoke()).Returns(1.0f);
			MockTimeget_deltaTimeHelper.Instance = mockTimeHelper.Object;

			this.context.AddCachedSprite(ObjectPath.CaptainSpecialVote);
			this.context.AddCachedSprite(ObjectPath.CaptainSpecialVoteCheck);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		try
		{
			MockTimeget_deltaTimeHelper.Instance = this.prevTimeDeltaHelper!;
			MockDestroyableSingletonget_InstanceHelper<MeetingHud>.Instance = this.prevDestroyableMeetingHelper!;
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = this.prevPlayerIdToByte!;
			InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = this.prevByteToPlayerId!;
		}
		finally
		{
			this.context.Dispose();
		}
	}

	[Fact]
	public void Initialize_RegistersMastermindRoleProperties()
	{
		// Arrange
		Mastermind mastermind = new();

		// Act
		initializeRole(mastermind, 1);

		// Assert
		Assert.Equal(ExtremeRoleId.Mastermind, mastermind.Core.Id);
		Assert.True(mastermind.IsNeutral());
		Assert.False(mastermind.CanKill);
		Assert.Equal((int)IRoleVoteModifier.ModOrder.MastermindSpecialVote, mastermind.Order);
	}

	[Theory]
	[InlineData((byte)2, 3, true)]
	[InlineData((byte)0, 1, true)]
	[InlineData(byte.MaxValue, 3, false)]
	[InlineData((byte)2, 0, false)]
	[InlineData((byte)2, -1, false)]
	public void SpecialVoteInfo_IsValid_ReturnsExpected(byte targetId, int voteNum, bool expected)
	{
		// Arrange
		Mastermind.SpecialVoteInfo voteInfo = new(targetId, voteNum);

		// Act
		bool actual = voteInfo.IsValid;

		// Assert
		Assert.Equal(expected, actual);
	}

	[Fact]
	public void SpecialVoteInfo_Invalid_IsInvalid()
	{
		// Arrange
		Mastermind.SpecialVoteInfo invalidInfo = Mastermind.SpecialVoteInfo.Invalid;

		// Act
		bool isValid = invalidInfo.IsValid;

		// Assert
		Assert.False(isValid);
	}

	[Fact]
	public void SpecialVoteInfo_Default_IsInvalid()
	{
		// Arrange
		Mastermind.SpecialVoteInfo defaultInfo = default;

		// Act
		bool isValid = defaultInfo.IsValid;

		// Assert
		Assert.False(isValid);
	}

	[Fact]
	public void UseAbility_WhenMastermindExists_SharesTargetAndVoteNum()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;
		int sharedVoteNum = 3;

		Mastermind mastermind = new();
		initializeRole(mastermind, rolePlayerId);

		Mock<MessageReader> mockReader = new();
		mockReader.SetupSequence(r => r.ReadByte())
			.Returns(rolePlayerId)
			.Returns(targetPlayerId);
		mockReader.Setup(r => r.ReadPackedInt32()).Returns(sharedVoteNum);
		MessageReader reader = mockReader.Object;

		NetworkedPlayerInfo rolePlayer = createMockNetworkedPlayerInfo(rolePlayerId);
		VoteInfoCollector collector = new();

		// Act
		Mastermind.UseAbility(ref reader);

		// Assert
		List<VoteInfo> moddedVotes = [.. mastermind.GetModdedVoteInfo(collector, rolePlayer)];
		Assert.Single(moddedVotes);
		Assert.Equal(new VoteInfo(rolePlayerId, targetPlayerId, sharedVoteNum), moddedVotes[0]);
	}

	[Fact]
	public void UseAbility_WhenRolePlayerIsNotMastermind_DoesNotModifyMastermind()
	{
		// Arrange
		byte mastermindId = 1;
		byte otherPlayerId = 99;
		byte targetPlayerId = 2;

		Mastermind mastermind = new();
		initializeRole(mastermind, mastermindId);

		Mock<MessageReader> mockReader = new();
		mockReader.SetupSequence(r => r.ReadByte())
			.Returns(otherPlayerId)
			.Returns(targetPlayerId);
		mockReader.Setup(r => r.ReadPackedInt32()).Returns(3);
		MessageReader reader = mockReader.Object;

		NetworkedPlayerInfo rolePlayer = createMockNetworkedPlayerInfo(mastermindId);
		VoteInfoCollector collector = new();

		// Act
		Mastermind.UseAbility(ref reader);

		// Assert
		List<VoteInfo> moddedVotes = [.. mastermind.GetModdedVoteInfo(collector, rolePlayer)];
		Assert.Empty(moddedVotes);
	}

	[Fact]
	public void ModifiedVote_WhenTargetExistsInVoteResult_AddsSpecialVoteNum()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;

		Mastermind mastermind = new();
		initializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetPlayerId, 3));

		Dictionary<byte, byte> voteTargets = new() { [rolePlayerId] = targetPlayerId };
		Dictionary<byte, int> voteResults = new() { [targetPlayerId] = 2 };

		// Act
		mastermind.ModifiedVote(rolePlayerId, ref voteTargets, ref voteResults);

		// Assert
		Assert.Equal(5, voteResults[targetPlayerId]);
	}

	[Fact]
	public void ModifiedVote_WhenTargetNotInVoteResult_SetsSpecialVoteNum()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;

		Mastermind mastermind = new();
		initializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetPlayerId, 3));

		Dictionary<byte, byte> voteTargets = new() { [rolePlayerId] = targetPlayerId };
		Dictionary<byte, int> voteResults = [];

		// Act
		mastermind.ModifiedVote(rolePlayerId, ref voteTargets, ref voteResults);

		// Assert
		Assert.True(voteResults.ContainsKey(targetPlayerId));
		Assert.Equal(3, voteResults[targetPlayerId]);
	}

	[Theory]
	[InlineData(byte.MaxValue, 0)]
	[InlineData((byte)2, 0)]
	public void ModifiedVote_WhenSpecialVoteIsInvalid_DoesNotModifyVoteResult(byte targetId, int voteNum)
	{
		// Arrange
		byte rolePlayerId = 1;

		Mastermind mastermind = new();
		initializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetId, voteNum));

		Dictionary<byte, byte> voteTargets = new() { [rolePlayerId] = 2 };
		Dictionary<byte, int> voteResults = [];

		// Act
		mastermind.ModifiedVote(rolePlayerId, ref voteTargets, ref voteResults);

		// Assert
		Assert.Empty(voteResults);
	}

	[Fact]
	public void GetModdedVoteInfo_WhenSpecialVoteIsValid_ReturnsExpectedVoteInfo()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;
		int voteNum = 4;

		Mastermind mastermind = new();
		initializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetPlayerId, voteNum));

		NetworkedPlayerInfo rolePlayer = createMockNetworkedPlayerInfo(rolePlayerId);
		VoteInfoCollector collector = new();

		// Act
		List<VoteInfo> moddedVotes = [.. mastermind.GetModdedVoteInfo(collector, rolePlayer)];

		// Assert
		Assert.Single(moddedVotes);
		Assert.Equal(new VoteInfo(rolePlayerId, targetPlayerId, voteNum), moddedVotes[0]);
	}

	[Theory]
	[InlineData(byte.MaxValue, 0)]
	[InlineData((byte)2, 0)]
	public void GetModdedVoteInfo_WhenSpecialVoteIsInvalid_ReturnsEmpty(byte targetId, int voteNum)
	{
		// Arrange
		byte rolePlayerId = 1;

		Mastermind mastermind = new();
		initializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetId, voteNum));

		NetworkedPlayerInfo rolePlayer = createMockNetworkedPlayerInfo(rolePlayerId);
		VoteInfoCollector collector = new();

		// Act
		List<VoteInfo> moddedVotes = [.. mastermind.GetModdedVoteInfo(collector, rolePlayer)];

		// Assert
		Assert.Empty(moddedVotes);
	}

	[Fact]
	public void ResetModifier_WhenSpecialVoteIsValid_ClearsSpecialVoteAndChargedVote()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;

		Mastermind mastermind = new();
		initializeMastermindWithInfiniteTasksDisabled(mastermind, rolePlayerId);
		chargeVotesViaCompletedTasks(mastermind, rolePlayerId, 2);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetPlayerId, 2));

		Mock<PlayerVoteArea> mockArea = new(IntPtr.Zero);
		NetworkedPlayerInfo rolePlayer = createMockNetworkedPlayerInfo(rolePlayerId);
		VoteInfoCollector collector = new();

		// Act
		mastermind.ResetModifier();

		// Assert
		List<VoteInfo> moddedVotes = [.. mastermind.GetModdedVoteInfo(collector, rolePlayer)];
		bool blockedAfterReset = mastermind.IsBlockMeetingButtonAbility(mockArea.Object);
		Assert.Empty(moddedVotes);
		Assert.True(blockedAfterReset);
	}

	[Fact]
	public void ResetModifier_WhenSpecialVoteIsInvalid_KeepsChargedVote()
	{
		// Arrange
		byte rolePlayerId = 1;

		Mastermind mastermind = new();
		initializeMastermindWithInfiniteTasksDisabled(mastermind, rolePlayerId);
		chargeVotesViaCompletedTasks(mastermind, rolePlayerId, 2);
		Mock<PlayerVoteArea> mockArea = new(IntPtr.Zero);

		// Act
		mastermind.ResetModifier();

		// Assert
		bool blockedAfterReset = mastermind.IsBlockMeetingButtonAbility(mockArea.Object);
		Assert.False(blockedAfterReset);
	}

	[Fact]
	public void CreateAbilityAction_SendsRpcWithSpecialVoteInfoAndUpdatesLocalState()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;
		int expectedVoteNum = 2;

		Mastermind mastermind = new();
		initializeMastermindWithInfiniteTasksDisabled(mastermind, rolePlayerId);
		chargeVotesViaCompletedTasks(mastermind, rolePlayerId, expectedVoteNum);

		Mock<SpriteRenderer> mockBackground = new(IntPtr.Zero);
		Mock<TextMeshPro> mockLevelText = new(IntPtr.Zero);
		Mock<Transform> mockLevelTransform = new(IntPtr.Zero);
		mockLevelText.SetupGet(t => t.transform).Returns(mockLevelTransform.Object);

		Mock<SpriteRenderer> mockCheckMark = new(IntPtr.Zero);
		Mock<Transform> mockCheckMarkTransform = new(IntPtr.Zero);
		Mock<GameObject> mockCheckMarkGameObject = new(IntPtr.Zero);
		mockCheckMark.SetupGet(r => r.transform).Returns(mockCheckMarkTransform.Object);
		mockCheckMark.SetupGet(r => r.gameObject).Returns(mockCheckMarkGameObject.Object);

		MockObjectInstantiateHelper5 prevInst5 = MockObjectInstantiateHelper5.Instance;
		MockObjectInstantiateHelper10 prevInst10 = MockObjectInstantiateHelper10.Instance;
		try
		{
			Mock<MockObjectInstantiateHelper5> mockInstantiate5 = new();
			mockInstantiate5
				.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
				.Returns(mockCheckMark.Object);
			MockObjectInstantiateHelper5.Instance = mockInstantiate5.Object;

			Mock<MockObjectInstantiateHelper10> mockInstantiate10 = new();
			mockInstantiate10
				.Setup(x => x.Invoke(It.IsAny<Il2CppSystem.Object>(), It.IsAny<Transform>()))
				.Returns(mockCheckMark.Object);
			MockObjectInstantiateHelper10.Instance = mockInstantiate10.Object;

			Mock<PlayerVoteArea> mockArea = new(IntPtr.Zero);
			mockArea.SetupGet(a => a.PlayerId).Returns(targetPlayerId);
			mockArea.SetupGet(a => a.Background).Returns(mockBackground.Object);
			mockArea.SetupGet(a => a.LevelNumberText).Returns(mockLevelText.Object);

			NetworkedPlayerInfo rolePlayer = createMockNetworkedPlayerInfo(rolePlayerId);
			VoteInfoCollector collector = new();
			this.context.ResetRpcBuffers();
			this.context.ClientMock.Invocations.Clear();
			Action action = mastermind.CreateAbilityAction(mockArea.Object);

			// Act
			action();

			// Assert
			this.context.ClientMock.Verify(
				c => c.StartRpcImmediately(
					It.IsAny<uint>(),
					(byte)RPCOperator.Command.MastermindAbility,
					SendOption.Reliable,
					-1),
				Times.Once);
			Assert.Equal([rolePlayerId, targetPlayerId], this.context.WrittenBytes);
			Assert.Equal([expectedVoteNum], this.context.WrittenPackedInts);
			List<VoteInfo> moddedVotes = [.. mastermind.GetModdedVoteInfo(collector, rolePlayer)];
			Assert.Single(moddedVotes);
			Assert.Equal(new VoteInfo(rolePlayerId, targetPlayerId, expectedVoteNum), moddedVotes[0]);
		}
		finally
		{
			MockObjectInstantiateHelper5.Instance = prevInst5;
			MockObjectInstantiateHelper10.Instance = prevInst10;
		}
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenImpostorVisionEnabled_ReturnsImpostorRed()
	{
		// Arrange
		Mastermind mastermind = new();
		initializeRole(mastermind, 1);
		SpecialImpostor impRole = new();
		initializeRole(impRole, 2);

		// Act
		Color impColor = mastermind.GetTargetRoleSeeColor(impRole, 2);

		// Assert
		Assert.Equal(Palette.ImpostorRed, impColor);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenNeutralVisionEnabled_ReturnsNeutralColor()
	{
		// Arrange
		Mastermind mastermind = new();
		initializeRole(mastermind, 1);
		Jester neutralRole = new();
		initializeRole(neutralRole, 3);

		// Act
		Color neutralColor = mastermind.GetTargetRoleSeeColor(neutralRole, 3);

		// Assert
		Assert.Equal(ColorPalette.NeutralColor, neutralColor);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenLiberalVisionEnabled_ReturnsLiberalColor()
	{
		// Arrange
		Mastermind mastermind = new();
		initializeRole(mastermind, 1);
		SpecialDove liberalRole = new();
		initializeRole(liberalRole, 4);

		// Act
		Color liberalColor = mastermind.GetTargetRoleSeeColor(liberalRole, 4);

		// Assert
		Assert.Equal(ColorPalette.LiberalColor, liberalColor);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenVisionFlagsDisabled_ReturnsWhite()
	{
		// Arrange
		Mastermind mastermind = new();
		mastermind.CreateRoleAllOption();
		this.context.SetOptionSelection(mastermind.Loader, Mastermind.MastermindOption.CanSeeImpostor, 0);
		this.context.SetOptionSelection(mastermind.Loader, Mastermind.MastermindOption.CanSeeNeutral, 0);
		this.context.SetOptionSelection(mastermind.Loader, Mastermind.MastermindOption.CanSeeLiberal, 0);
		mastermind.Initialize();
		ExtremeRoleManager.GameRole[1] = mastermind;

		// Act
		Color fallback = mastermind.GetTargetRoleSeeColor(new SpecialImpostor(), 2);

		// Assert
		Assert.Equal(Palette.White, fallback);
	}

	[Fact]
	public void ModifiedWinPlayer_TriggersWinWhenThreeOrFewerAlive()
	{
		// Arrange
		Mastermind mastermind = new();
		initializeRole(mastermind, 1);
		ExtremeRoleManager.GameRole[1] = mastermind;
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("LocalPlayer");
		this.context.LocalPlayerInfoMock.SetupGet(d => d.DefaultOutfit).Returns(outfit.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		WinnerContainer winners = new();
		Mock<CachedPlayerData> cachedWinner = new(IntPtr.Zero);
		cachedWinner.SetupGet(c => c.PlayerName).Returns("LocalPlayer");
		Dictionary<byte, CachedPlayerData> pool = (Dictionary<byte, CachedPlayerData>)typeof(WinnerContainer)
			.GetField("allWinnerPool", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(winners)!;
		pool[1] = cachedWinner.Object;

		// Act
		mastermind.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, winners);

		// Assert
		Assert.Equal(RoleGameOverReason.MastermindDeathGame, (RoleGameOverReason)ExtremeRolesPlugin.ShipState.EndReason);
		Assert.True(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void ModifiedWinPlayer_WhenMoreThanThreeAlive_DoesNotOverrideWinners()
	{
		// Arrange
		Mastermind mastermind = new();
		initializeRole(mastermind, 1);
		List<NetworkedPlayerInfo> players = [];
		for (byte i = 1; i <= 4; i++)
		{
			var (_, info) = RoleTestContext.CreatePlayerMock(i, $"P{i}", Vector3.zero, false, false);
			players.Add(info.Object);
		}
		this.context.SetupGameData([.. players]);
		WinnerContainer winners = new();
		Mock<CachedPlayerData> cachedWinner = new(IntPtr.Zero);
		cachedWinner.SetupGet(c => c.PlayerName).Returns("LocalPlayer");
		Dictionary<byte, CachedPlayerData> pool = (Dictionary<byte, CachedPlayerData>)typeof(WinnerContainer)
			.GetField("allWinnerPool", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(winners)!;
		pool[1] = cachedWinner.Object;
		winners.AddPlusWinner(players[0]);

		// Act
		mastermind.ModifiedWinPlayer(players[0], GameOverReason.CrewmatesByVote, winners);

		// Assert
		Assert.Single(winners.PlusedWinner);
		Assert.NotEqual(RoleGameOverReason.MastermindDeathGame, (RoleGameOverReason)ExtremeRolesPlugin.ShipState.EndReason);
	}

	[Fact]
	public void Update_DuringMeeting_CreatesAndUpdatesMeetingVoteText()
	{
		// Arrange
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
		text.SetupProperty(t => t.text);
		Mock<TaskPanelBehaviour> panel = new(IntPtr.Zero);
		panel.SetupGet(p => p.taskText).Returns(text.Object);
		this.context.HudMock.SetupGet(h => h.TaskPanel).Returns(panel.Object);

		Mock<MeetingHud> meeting = new(IntPtr.Zero);
		meeting.SetupGet(m => m.transform).Returns(tf.Object);
		this.context.SetMeetingHud(meeting.Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Meeting);

		Mastermind mastermind = new();
		initializeRole(mastermind, 1);

		// Act
		mastermind.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.NotEmpty(text.Object.text);
		go.Verify(g => g.SetActive(true), Times.Once);
	}

	[Fact]
	public void Update_WhenInfiniteTasksEnabledAndThresholdMet_ReplacesTasksViaRpc()
	{
		// Arrange
		Mock<IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetInt(Int32OptionNames.NumShortTasks)).Returns(1);
		opts.Setup(o => o.GetInt(Int32OptionNames.NumCommonTasks)).Returns(1);
		opts.Setup(o => o.GetInt(Int32OptionNames.NumLongTasks)).Returns(1);
		Mock<GameOptionsManager> optsMgr = new(IntPtr.Zero);
		optsMgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> optsHelper = new();
		optsHelper.Setup(h => h.Invoke()).Returns(optsMgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optsHelper.Object;

		Mock<NormalPlayerTask> taskPrefab = new(IntPtr.Zero);
		taskPrefab.SetupGet(t => t.Index).Returns(1);
		Il2CppReferenceArray<NormalPlayerTask> taskArr = new([taskPrefab.Object]);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.ShortTasks).Returns(taskArr);
		ship.SetupGet(s => s.CommonTasks).Returns(taskArr);
		ship.SetupGet(s => s.LongTasks).Returns(taskArr);
		this.context.SetShipStatus(ship.Object);

		Mastermind mastermind = new();
		mastermind.CreateRoleAllOption();
		this.context.SetOptionSelection(mastermind.Loader, Mastermind.MastermindOption.InfiniteTasks, 1);
		this.context.SetOptionSelection(mastermind.Loader, Mastermind.MastermindOption.TaskAddProgressThreshold, 0);
		mastermind.Initialize();
		ExtremeRoleManager.GameRole[1] = mastermind;

		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(1, 1, 1, false, false);
		this.context.SetupGameData(player.Data);
		mastermind.Update(player);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		mastermind.Update(player);

		// Assert
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ReplaceTask,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1], this.context.WrittenBytes);
	}

	[Fact]
	public void Update_WhenTaskPhaseInactive_DoesNotChargeVote()
	{
		// Arrange
		Mastermind mastermind = new();
		initializeMastermindWithInfiniteTasksDisabled(mastermind, 1);
		this.context.SetProgressState(GameProgressSystem.Progress.None);
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, false, false);
		this.context.SetupGameData(player.Data);
		Mock<PlayerVoteArea> mockArea = new(IntPtr.Zero);

		// Act
		mastermind.Update(player);
		mastermind.Update(player);

		// Assert
		Assert.True(mastermind.IsBlockMeetingButtonAbility(mockArea.Object));
	}

	[Fact]
	public void ResetOnMeetingStart_HidesPlayerIcons()
	{
		// Arrange
		Mastermind mastermind = new();
		initializeRole(mastermind, 1);
		Mock<GameObject> poolGo = new(IntPtr.Zero);
		Mock<PoolablePlayer> poolMock = new(IntPtr.Zero);
		poolMock.SetupGet(p => p.gameObject).Returns(poolGo.Object);
		playerIconsField.SetValue(mastermind, new Dictionary<byte, PoolablePlayer> { [2] = poolMock.Object });

		// Act
		mastermind.ResetOnMeetingStart();

		// Assert
		poolGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void ResetOnMeetingEnd_ShowsOnlyVisibleRoleIconsAndArrangesGrid()
	{
		// Arrange
		Mastermind mastermind = new();
		initializeRole(mastermind, 1);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialImpostor();

		Mock<GameObject> crewGo = new(IntPtr.Zero);
		Mock<Transform> crewTf = new(IntPtr.Zero);
		Mock<PoolablePlayer> crewPool = new(IntPtr.Zero);
		crewPool.SetupGet(p => p.gameObject).Returns(crewGo.Object);
		crewPool.SetupGet(p => p.transform).Returns(crewTf.Object);

		Mock<GameObject> impGo = new(IntPtr.Zero);
		Mock<Transform> impTf = new(IntPtr.Zero);
		Mock<PoolablePlayer> impPool = new(IntPtr.Zero);
		impPool.SetupGet(p => p.gameObject).Returns(impGo.Object);
		impPool.SetupGet(p => p.transform).Returns(impTf.Object);

		Mock<GridArrange> gridMock = new(IntPtr.Zero);
		gridField.SetValue(mastermind, gridMock.Object);
		playerIconsField.SetValue(mastermind, new Dictionary<byte, PoolablePlayer>
		{
			[2] = crewPool.Object,
			[3] = impPool.Object,
		});

		// Act
		mastermind.ResetOnMeetingEnd(null);

		// Assert
		crewGo.Verify(g => g.SetActive(false), Times.Once);
		impGo.Verify(g => g.SetActive(true), Times.Once);
		gridMock.Verify(g => g.ArrangeChilds(), Times.Once);
	}

	private static InnerNet.PlayerId createPlayerId(byte value)
	{
		object boxed = default(InnerNet.PlayerId);
		playerIdValueField.SetValue(boxed, value);
		return (InnerNet.PlayerId)boxed;
	}

	private static void initializeRole(SingleRoleBase role, byte playerId)
	{
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[playerId] = role;
	}

	private void initializeMastermindWithInfiniteTasksDisabled(Mastermind mastermind, byte playerId)
	{
		mastermind.CreateRoleAllOption();
		this.context.SetOptionSelection(mastermind.Loader, Mastermind.MastermindOption.InfiniteTasks, 0);
		this.context.SetOptionSelection(mastermind.Loader, Mastermind.MastermindOption.VoteGainPerTask, 9);
		mastermind.Initialize();
		ExtremeRoleManager.GameRole[playerId] = mastermind;
	}

	private static NetworkedPlayerInfo createMockNetworkedPlayerInfo(byte playerId)
	{
		var (_, info) = RoleTestContext.CreatePlayerMock(playerId, $"P{playerId}", Vector3.zero, false, false);
		return info.Object;
	}

	private void chargeVotesViaCompletedTasks(Mastermind mastermind, byte playerId, int completedTaskCount)
	{
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(playerId, completedTaskCount, completedTaskCount, false, false);
		this.context.SetupGameData(player.Data);
		mastermind.Update(player);
		mastermind.Update(player);
	}
}
