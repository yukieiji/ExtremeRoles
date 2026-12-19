using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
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

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MastermindTests : IDisposable
{
	private static readonly FieldInfo playerIdValueField = typeof(InnerNet.PlayerId).GetField("Value")!;

	private readonly InnerNet.MockPlayerIdop_ImplicitHelper? prevPlayerIdToByte;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper2? prevByteToPlayerId;
	private readonly Mock<AmongUsClient> mockClient;
	private readonly Mock<MessageWriter> mockWriter;
	private readonly Mock<PlayerControl> mockLocalPlayer;

	public MastermindTests()
	{
		this.prevPlayerIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		this.prevByteToPlayerId = InnerNet.MockPlayerIdop_ImplicitHelper2.Instance;

		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupObjectImplicitHelpers();
		MockSetupHelper.SetupPlayerVoteAreaMocks();
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();

		var mockPlayerIdToByte = new Mock<InnerNet.MockPlayerIdop_ImplicitHelper>();
		mockPlayerIdToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>()))
			.Returns((InnerNet.PlayerId id) => id.Value);
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = mockPlayerIdToByte.Object;

		var mockByteToPlayerId = new Mock<InnerNet.MockPlayerIdop_ImplicitHelper2>();
		mockByteToPlayerId.Setup(h => h.Invoke(It.IsAny<byte>()))
			.Returns(createPlayerId);
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = mockByteToPlayerId.Object;

		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);

		SetupLobbyBehaviourMock();

		this.mockClient = MockSetupHelper.SetupAmongUsClientMock();
		this.mockWriter = new Mock<MessageWriter>(IntPtr.Zero);
		this.mockClient.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(this.mockWriter.Object);

		this.mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		this.mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)1);

		MockSetupHelper.SetupGameDataMock();

		var mockMeetingHelper = new Mock<MockMeetingHudget_InstanceHelper>();
		mockMeetingHelper.Setup(h => h.Invoke()).Returns((MeetingHud)null!);
		MockMeetingHudget_InstanceHelper.Instance = mockMeetingHelper.Object;

		var mockDestroyableMeetingHelper = new Mock<MockDestroyableSingletonget_InstanceHelper<MeetingHud>>();
		mockDestroyableMeetingHelper.Setup(x => x.Invoke()).Returns((MeetingHud)null!);
		MockDestroyableSingletonget_InstanceHelper<MeetingHud>.Instance = mockDestroyableMeetingHelper.Object;

		var mockExileHelper = new Mock<MockExileControllerget_InstanceHelper>();
		mockExileHelper.Setup(h => h.Invoke()).Returns((ExileController)null!);
		MockExileControllerget_InstanceHelper.Instance = mockExileHelper.Object;

		if (ExtremeRoles.GameMode.ExtremeGameModeManager.Instance == null)
		{
			ExtremeRoles.GameMode.ExtremeGameModeManager.Create(GameModes.Normal);
		}
		MockSetupHelper.SetupGameOptionsManagerMock();
		MockSetupHelper.SetupOptionManager();

		if (ExtremeRolesPlugin.ShipState == null)
		{
			var shipStateProp = typeof(ExtremeRolesPlugin).GetProperty(
				nameof(ExtremeRolesPlugin.ShipState),
				BindingFlags.Public | BindingFlags.Static);
			shipStateProp?.SetValue(null, new ExtremeRoles.Module.ExtremeShipStatus.ExtremeShipStatus());
		}

		ExtremeRoleManager.GameRole.Clear();
	}

	public void Dispose()
	{
		ExtremeRoleManager.GameRole.Clear();
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = this.prevPlayerIdToByte!;
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = this.prevByteToPlayerId!;
	}

	private static InnerNet.PlayerId createPlayerId(byte value)
	{
		object boxed = default(InnerNet.PlayerId);
		playerIdValueField.SetValue(boxed, value);
		return (InnerNet.PlayerId)boxed;
	}

	private static void SetupLobbyBehaviourMock()
	{
		var mockLobby = new Mock<LobbyBehaviour>(IntPtr.Zero);
		var mockLobbyHelper = new Mock<MockLobbyBehaviourget_InstanceHelper>();
		mockLobbyHelper.Setup(x => x.Invoke()).Returns(mockLobby.Object);
		MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;
	}

	private static void InitializeRole(SingleRoleBase role, byte playerId)
	{
		role.CreateRoleAllOption();
		role.Initialize();

		ExtremeRoleManager.GameRole[playerId] = role;
	}

	private static void InitializeMastermindWithInfiniteTasksDisabled(Mastermind mastermind, byte playerId)
	{
		mastermind.CreateRoleAllOption();
		if (mastermind.Loader.TryGet(Mastermind.MastermindOption.InfiniteTasks, out var infiniteTaskOpt) &&
			infiniteTaskOpt != null)
		{
			infiniteTaskOpt.Selection = 0;
		}
		if (mastermind.Loader.TryGet(Mastermind.MastermindOption.VoteGainPerTask, out var voteGainOpt) &&
			voteGainOpt != null)
		{
			voteGainOpt.Selection = 9;
		}
		mastermind.Initialize();

		ExtremeRoleManager.GameRole[playerId] = mastermind;
	}

	private static NetworkedPlayerInfo CreateMockNetworkedPlayerInfo(byte playerId)
	{
		var mockPlayerInfo = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockPlayerInfo.SetupGet(p => p.PlayerId).Returns(playerId);
		return mockPlayerInfo.Object;
	}

	private static void ChargeVotesViaCompletedTasks(Mastermind mastermind, byte playerId, int completedTaskCount)
	{
		ExtremeSystemTypeManager.Instance.CreateOrGet<GameProgressSystem>(ExtremeSystemType.GameProgress);
		GameProgressSystem.Current = GameProgressSystem.Progress.RoleSetUpEnd;
		GameProgressSystem.Current = GameProgressSystem.Progress.Task;

		var mockTimeHelper = new Mock<MockTimeget_deltaTimeHelper>();
		mockTimeHelper.Setup(x => x.Invoke()).Returns(1.0f);
		MockTimeget_deltaTimeHelper.Instance = mockTimeHelper.Object;

		var mockPlayerControl = new Mock<PlayerControl>(IntPtr.Zero);
		mockPlayerControl.SetupGet(p => p.PlayerId).Returns(playerId);

		var tasks = new NetworkedPlayerInfo.TaskInfo[completedTaskCount];
		for (int i = 0; i < completedTaskCount; i++)
		{
			var mockTask = new Mock<NetworkedPlayerInfo.TaskInfo>(IntPtr.Zero);
			mockTask.SetupGet(t => t.Complete).Returns(true);
			mockTask.SetupGet(t => t.Id).Returns((uint)(i + 1));
			tasks[i] = mockTask.Object;
		}

		var mockTasksList = new Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>>(IntPtr.Zero);
		mockTasksList.SetupGet(l => l.Count).Returns(tasks.Length);
		mockTasksList.Setup(l => l[It.IsAny<int>()]).Returns((int i) => tasks[i]);

		var mockEnum = new Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>.Enumerator>(IntPtr.Zero);
		int enumIndex = -1;
		mockEnum.Setup(e => e.MoveNext()).Returns(() =>
		{
			enumIndex++;
			return enumIndex < tasks.Length;
		});
		mockEnum.SetupGet(e => e.Current).Returns(() => tasks[enumIndex]);
		mockTasksList.Setup(l => l.GetEnumerator()).Returns(mockEnum.Object);

		var mockPlayerInfo = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockPlayerInfo.SetupGet(p => p.PlayerId).Returns(playerId);
		mockPlayerInfo.SetupGet(p => p.IsDead).Returns(false);
		mockPlayerInfo.SetupGet(p => p.Disconnected).Returns(false);
		mockPlayerInfo.SetupGet(p => p.Object).Returns(mockPlayerControl.Object);
		mockPlayerInfo.SetupGet(p => p.Tasks).Returns(mockTasksList.Object);

		var mockGameData = MockSetupHelper.SetupGameDataMock();
		mockGameData.Setup(g => g.GetPlayerById(playerId)).Returns(mockPlayerInfo.Object);

		mastermind.Update(mockPlayerControl.Object);
		mastermind.Update(mockPlayerControl.Object);
	}

	[Fact]
	public void Initialize_RegistersMastermindRoleProperties()
	{
		// Arrange
		var mastermind = new Mastermind();

		// Act
		InitializeRole(mastermind, 1);

		// Assert
		Assert.Equal(ExtremeRoleId.Mastermind, mastermind.Core.Id);
		Assert.True(mastermind.IsNeutral());
		Assert.False(mastermind.CanKill);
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
		var voteInfo = new Mastermind.SpecialVoteInfo(targetId, voteNum);

		// Act
		bool actual = voteInfo.IsValid;

		// Assert
		Assert.Equal(expected, actual);
	}

	[Fact]
	public void SpecialVoteInfo_InvalidAndDefault_AreInvalid()
	{
		// Arrange
		var invalidInfo = Mastermind.SpecialVoteInfo.Invalid;
		Mastermind.SpecialVoteInfo defaultInfo = default;

		// Act
		bool invalidIsValid = invalidInfo.IsValid;
		bool defaultIsValid = defaultInfo.IsValid;

		// Assert
		Assert.False(invalidIsValid);
		Assert.False(defaultIsValid);
	}

	[Fact]
	public void UseAbility_WhenMastermindExists_SharesTargetAndVoteNum()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;
		int sharedVoteNum = 3;

		var mastermind = new Mastermind();
		InitializeRole(mastermind, rolePlayerId);

		var mockReader = new Mock<MessageReader>();
		mockReader.SetupSequence(r => r.ReadByte())
			.Returns(rolePlayerId)
			.Returns(targetPlayerId);
		mockReader.Setup(r => r.ReadPackedInt32()).Returns(sharedVoteNum);
		var reader = mockReader.Object;

		var voteTargets = new Dictionary<byte, byte> { { rolePlayerId, targetPlayerId } };
		var voteResults = new Dictionary<byte, int>();
		var rolePlayer = CreateMockNetworkedPlayerInfo(rolePlayerId);
		var collector = new VoteInfoCollector();

		// Act
		Mastermind.UseAbility(ref reader);
		mastermind.ModifiedVote(rolePlayerId, ref voteTargets, ref voteResults);
		var moddedVotes = new List<VoteInfo>(mastermind.GetModdedVoteInfo(collector, rolePlayer));

		// Assert
		Assert.True(voteResults.ContainsKey(targetPlayerId));
		Assert.Equal(sharedVoteNum, voteResults[targetPlayerId]);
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

		var mastermind = new Mastermind();
		InitializeRole(mastermind, mastermindId);

		var mockReader = new Mock<MessageReader>();
		mockReader.SetupSequence(r => r.ReadByte())
			.Returns(otherPlayerId)
			.Returns(targetPlayerId);
		mockReader.Setup(r => r.ReadPackedInt32()).Returns(3);
		var reader = mockReader.Object;

		var rolePlayer = CreateMockNetworkedPlayerInfo(mastermindId);
		var collector = new VoteInfoCollector();

		// Act
		Mastermind.UseAbility(ref reader);
		var moddedVotes = new List<VoteInfo>(mastermind.GetModdedVoteInfo(collector, rolePlayer));

		// Assert
		Assert.Empty(moddedVotes);
	}

	[Fact]
	public void ModifiedVote_WhenTargetExistsInVoteResult_AddsSpecialVoteNum()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;

		var mastermind = new Mastermind();
		InitializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetPlayerId, 3));

		var voteTargets = new Dictionary<byte, byte> { { rolePlayerId, targetPlayerId } };
		var voteResults = new Dictionary<byte, int> { { targetPlayerId, 2 } };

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

		var mastermind = new Mastermind();
		InitializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetPlayerId, 3));

		var voteTargets = new Dictionary<byte, byte> { { rolePlayerId, targetPlayerId } };
		var voteResults = new Dictionary<byte, int>();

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

		var mastermind = new Mastermind();
		InitializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetId, voteNum));

		var voteTargets = new Dictionary<byte, byte> { { rolePlayerId, 2 } };
		var voteResults = new Dictionary<byte, int>();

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

		var mastermind = new Mastermind();
		InitializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetPlayerId, voteNum));

		var rolePlayer = CreateMockNetworkedPlayerInfo(rolePlayerId);
		var collector = new VoteInfoCollector();

		// Act
		var moddedVotes = new List<VoteInfo>(mastermind.GetModdedVoteInfo(collector, rolePlayer));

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

		var mastermind = new Mastermind();
		InitializeRole(mastermind, rolePlayerId);
		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetId, voteNum));

		var rolePlayer = CreateMockNetworkedPlayerInfo(rolePlayerId);
		var collector = new VoteInfoCollector();

		// Act
		var moddedVotes = new List<VoteInfo>(mastermind.GetModdedVoteInfo(collector, rolePlayer));

		// Assert
		Assert.Empty(moddedVotes);
	}

	[Fact]
	public void ResetModifier_WhenSpecialVoteIsValid_ClearsSpecialVoteAndChargedVote()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;

		var mastermind = new Mastermind();
		InitializeMastermindWithInfiniteTasksDisabled(mastermind, rolePlayerId);
		ChargeVotesViaCompletedTasks(mastermind, rolePlayerId, 2);

		var mockArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		bool blockedBeforeReset = mastermind.IsBlockMeetingButtonAbility(mockArea.Object);
		Assert.False(blockedBeforeReset);

		mastermind.SetTargetVote(new Mastermind.SpecialVoteInfo(targetPlayerId, 2));
		var rolePlayer = CreateMockNetworkedPlayerInfo(rolePlayerId);
		var collector = new VoteInfoCollector();

		// Act
		mastermind.ResetModifier();
		var moddedVotes = new List<VoteInfo>(mastermind.GetModdedVoteInfo(collector, rolePlayer));
		bool blockedAfterReset = mastermind.IsBlockMeetingButtonAbility(mockArea.Object);

		// Assert
		Assert.Empty(moddedVotes);
		Assert.True(blockedAfterReset);
	}

	[Fact]
	public void ResetModifier_WhenSpecialVoteIsInvalid_KeepsChargedVote()
	{
		// Arrange
		byte rolePlayerId = 1;

		var mastermind = new Mastermind();
		InitializeMastermindWithInfiniteTasksDisabled(mastermind, rolePlayerId);
		ChargeVotesViaCompletedTasks(mastermind, rolePlayerId, 2);

		var mockArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		bool blockedBeforeReset = mastermind.IsBlockMeetingButtonAbility(mockArea.Object);
		Assert.False(blockedBeforeReset);

		// Act
		mastermind.ResetModifier();
		bool blockedAfterReset = mastermind.IsBlockMeetingButtonAbility(mockArea.Object);

		// Assert
		Assert.False(blockedAfterReset);
	}

	[Fact]
	public void CreateAbilityAction_SendsRpcWithSpecialVoteInfoAndUpdatesLocalState()
	{
		// Arrange
		byte rolePlayerId = 1;
		byte targetPlayerId = 2;
		int expectedVoteNum = 2;

		var mastermind = new Mastermind();
		InitializeMastermindWithInfiniteTasksDisabled(mastermind, rolePlayerId);
		ChargeVotesViaCompletedTasks(mastermind, rolePlayerId, expectedVoteNum);

		var mockBackground = new Mock<SpriteRenderer>(IntPtr.Zero);
		var mockLevelText = new Mock<TextMeshPro>(IntPtr.Zero);
		var mockLevelTransform = new Mock<Transform>(IntPtr.Zero);
		mockLevelText.SetupGet(t => t.transform).Returns(mockLevelTransform.Object);

		var mockCheckMark = new Mock<SpriteRenderer>(IntPtr.Zero);
		var mockCheckMarkTransform = new Mock<Transform>(IntPtr.Zero);
		var mockCheckMarkGameObject = new Mock<GameObject>(IntPtr.Zero);
		mockCheckMark.SetupGet(r => r.transform).Returns(mockCheckMarkTransform.Object);
		mockCheckMark.SetupGet(r => r.gameObject).Returns(mockCheckMarkGameObject.Object);

		var mockInstantiate5 = new Mock<MockObjectInstantiateHelper5>();
		mockInstantiate5.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns(mockCheckMark.Object);
		MockObjectInstantiateHelper5.Instance = mockInstantiate5.Object;

		var mockInstantiate10 = new Mock<MockObjectInstantiateHelper10>();
		mockInstantiate10.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns(mockCheckMark.Object);
		MockObjectInstantiateHelper10.Instance = mockInstantiate10.Object;

		var mockSprite = new Mock<Sprite>(IntPtr.Zero);
		LruCache<string, Sprite>.Add($"{ObjectPath.CaptainSpecialVoteCheck}115", mockSprite.Object);

		var mockArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockArea.SetupGet(a => a.PlayerId).Returns(targetPlayerId);
		mockArea.SetupGet(a => a.Background).Returns(mockBackground.Object);
		mockArea.SetupGet(a => a.LevelNumberText).Returns(mockLevelText.Object);

		var rolePlayer = CreateMockNetworkedPlayerInfo(rolePlayerId);
		var collector = new VoteInfoCollector();

		this.mockClient.Invocations.Clear();
		this.mockWriter.Invocations.Clear();

		// Act
		Action action = mastermind.CreateAbilityAction(mockArea.Object);
		action();
		var moddedVotes = new List<VoteInfo>(mastermind.GetModdedVoteInfo(collector, rolePlayer));

		// Assert
		this.mockClient.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.MastermindAbility,
				SendOption.Reliable,
				-1),
			Times.Once);
		this.mockWriter.Verify(w => w.Write(rolePlayerId), Times.Once);
		this.mockWriter.Verify(w => w.Write(targetPlayerId), Times.Once);
		this.mockWriter.Verify(w => w.WritePacked(expectedVoteNum), Times.Once);
		Assert.Single(moddedVotes);
		Assert.Equal(new VoteInfo(rolePlayerId, targetPlayerId, expectedVoteNum), moddedVotes[0]);
	}

	[Fact]
	public void GetTargetRoleSeeColor_ReturnsTargetColorsWhenEnabled()
	{
		// Arrange
		var mastermind = new Mastermind();
		InitializeRole(mastermind, 1);

		var impRole = new SpecialImpostor();
		InitializeRole(impRole, 2);

		var neutralRole = new Jester();
		InitializeRole(neutralRole, 3);

		var liberalRole = new SpecialDove();
		InitializeRole(liberalRole, 4);

		// Act
		Color impColor = mastermind.GetTargetRoleSeeColor(impRole, 2);
		Color neutralColor = mastermind.GetTargetRoleSeeColor(neutralRole, 3);
		Color liberalColor = mastermind.GetTargetRoleSeeColor(liberalRole, 4);

		// Assert
		Assert.Equal(Palette.ImpostorRed, impColor);
		Assert.Equal(ColorPalette.NeutralColor, neutralColor);
		Assert.Equal(ColorPalette.LiberalColor, liberalColor);
	}

	[Fact]
	public void ModifiedWinPlayer_TriggersWinWhenThreeOrFewerAlive()
	{
		// Arrange
		var mastermind = new Mastermind();
		InitializeRole(mastermind, 1);

		var mockPlayerControl = MockSetupHelper.SetupPlayerControlMocks();

		var mockMastermindInfo = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockMastermindInfo.SetupGet(p => p.PlayerId).Returns((byte)1);
		mockMastermindInfo.SetupGet(p => p.IsDead).Returns(false);
		mockMastermindInfo.SetupGet(p => p.Disconnected).Returns(false);
		mockMastermindInfo.SetupGet(p => p.Object).Returns(mockPlayerControl.Object);

		var mockGameData = MockSetupHelper.SetupGameDataMock();

		var players = new[] { mockMastermindInfo.Object };
		var mockList = new Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo>>(IntPtr.Zero);
		mockList.SetupGet(l => l.Count).Returns(players.Length);
		mockList.Setup(l => l[It.IsAny<int>()]).Returns((int i) => players[i]);

		var mockEnum = new Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo>.Enumerator>(IntPtr.Zero);
		int enumIndex = -1;
		mockEnum.Setup(e => e.MoveNext()).Returns(() =>
		{
			enumIndex++;
			return enumIndex < players.Length;
		});
		mockEnum.SetupGet(e => e.Current).Returns(() => players[enumIndex]);
		mockList.Setup(l => l.GetEnumerator()).Returns(mockEnum.Object);

		mockGameData.SetupGet(g => g.AllPlayers).Returns(mockList.Object);

		var winners = new WinnerContainer();

		// Act
		mastermind.ModifiedWinPlayer(mockMastermindInfo.Object, GameOverReason.CrewmatesByTask, winners);

		// Assert
		Assert.Equal(RoleGameOverReason.MastermindDeathGame, (RoleGameOverReason)ExtremeRolesPlugin.ShipState.EndReason);
	}
}
