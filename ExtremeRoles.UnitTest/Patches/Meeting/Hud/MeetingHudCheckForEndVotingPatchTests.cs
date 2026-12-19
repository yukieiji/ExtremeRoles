using System;
using System.Reflection;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Patches.Meeting.Hud;

namespace ExtremeRoles.UnitTest.Patches.Meeting.Hud;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MeetingHudCheckForEndVotingPatchTests : IDisposable
{
	private static readonly FieldInfo playerIdValueField = typeof(InnerNet.PlayerId).GetField("Value")!;

	private readonly InnerNet.MockPlayerIdop_ImplicitHelper? prevPlayerIdToByte;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper2? prevByteToPlayerId;

	public MeetingHudCheckForEndVotingPatchTests()
	{
		this.prevPlayerIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		this.prevByteToPlayerId = InnerNet.MockPlayerIdop_ImplicitHelper2.Instance;
		resetState();
	}

	public void Dispose()
	{
		resetState();
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = this.prevPlayerIdToByte!;
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = this.prevByteToPlayerId!;
	}

	private static InnerNet.PlayerId createPlayerId(byte value)
	{
		object boxed = default(InnerNet.PlayerId);
		playerIdValueField.SetValue(boxed, value);
		return (InnerNet.PlayerId)boxed;
	}

	private static void resetState()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();
		MockSetupHelper.SetupPlayerControlMocks();

		var mockPlayerIdToByte = new Mock<InnerNet.MockPlayerIdop_ImplicitHelper>();
		mockPlayerIdToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>()))
			.Returns((InnerNet.PlayerId id) => id.Value);
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = mockPlayerIdToByte.Object;

		var mockByteToPlayerId = new Mock<InnerNet.MockPlayerIdop_ImplicitHelper2>();
		mockByteToPlayerId.Setup(h => h.Invoke(It.IsAny<byte>()))
			.Returns(createPlayerId);
		InnerNet.MockPlayerIdop_ImplicitHelper2.Instance = mockByteToPlayerId.Object;
	}

	private static PlayerVoteArea createPlayerVoteArea(byte playerId, bool amDead, bool didVote)
	{
		var mockPva = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockPva.SetupGet(p => p.PlayerId).Returns(playerId);
		mockPva.SetupGet(p => p.AmDead).Returns(amDead);
		mockPva.SetupGet(p => p.DidVote).Returns(didVote);
		return mockPva.Object;
	}

	private static void addMonikaTrash(byte targetPlayerId)
	{
		var monikaSystem = new MonikaTrashSystem(true);
		ExtremeSystemTypeManager.Instance.TryAdd(ExtremeSystemType.MonikaTrashSystem, monikaSystem);

		var reader = new Mock<MessageReader>();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)MonikaTrashSystem.Ops.AddTrash)
			.Returns(targetPlayerId);
		monikaSystem.UpdateSystem(null!, reader.Object);
	}

	private static void addBlackmail(byte blackmailerId, byte targetPlayerId)
	{
		var blackmailerSystem = BlackmailerSystem.GetOrRegister();

		var reader = new Mock<MessageReader>();
		reader.SetupSequence(r => r.ReadByte())
			.Returns((byte)BlackmailerSystem.Ops.AddBlackmail)
			.Returns(blackmailerId)
			.Returns(targetPlayerId);
		blackmailerSystem.UpdateSystem(null!, reader.Object);
	}

	[Fact]
	public void IsAllPlayerVoted_WhenAllAlivePlayersVoted_ReturnsTrue()
	{
		// Arrange
		var states = new[]
		{
			createPlayerVoteArea(1, amDead: false, didVote: true),
			createPlayerVoteArea(2, amDead: false, didVote: true),
		};

		// Act
		bool result = MeetingHudCheckForEndVotingPatch.IsAllPlayerVoted(states);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsAllPlayerVoted_WhenNormalAlivePlayerHasNotVoted_ReturnsFalse()
	{
		// Arrange
		var states = new[]
		{
			createPlayerVoteArea(1, amDead: false, didVote: true),
			createPlayerVoteArea(2, amDead: false, didVote: false),
		};

		// Act
		bool result = MeetingHudCheckForEndVotingPatch.IsAllPlayerVoted(states);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAllPlayerVoted_WhenUnvotedPlayerIsDead_ReturnsTrue()
	{
		// Arrange
		var states = new[]
		{
			createPlayerVoteArea(1, amDead: false, didVote: true),
			createPlayerVoteArea(2, amDead: true, didVote: false),
		};

		// Act
		bool result = MeetingHudCheckForEndVotingPatch.IsAllPlayerVoted(states);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsAllPlayerVoted_WhenUnvotedPlayerIsMonikaTrash_ReturnsTrue()
	{
		// Arrange
		addMonikaTrash(2);
		var states = new[]
		{
			createPlayerVoteArea(1, amDead: false, didVote: true),
			createPlayerVoteArea(2, amDead: false, didVote: false),
		};

		// Act
		bool result = MeetingHudCheckForEndVotingPatch.IsAllPlayerVoted(states);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsAllPlayerVoted_WhenUnvotedPlayerIsBlackmailed_ReturnsTrue()
	{
		// Arrange
		addBlackmail(1, 2);
		var states = new[]
		{
			createPlayerVoteArea(1, amDead: false, didVote: true),
			createPlayerVoteArea(2, amDead: false, didVote: false),
		};

		// Act
		bool result = MeetingHudCheckForEndVotingPatch.IsAllPlayerVoted(states);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsAllPlayerVoted_WhenBlackmailedAndAnotherAlivePlayerUnvoted_ReturnsFalse()
	{
		// Arrange
		addBlackmail(1, 2);
		var states = new[]
		{
			createPlayerVoteArea(1, amDead: false, didVote: true),
			createPlayerVoteArea(2, amDead: false, didVote: false),
			createPlayerVoteArea(3, amDead: false, didVote: false),
		};

		// Act
		bool result = MeetingHudCheckForEndVotingPatch.IsAllPlayerVoted(states);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsAllPlayerVoted_WhenStateContainsNull_SkipsNullAndReturnsTrue()
	{
		// Arrange
		var states = new PlayerVoteArea[]
		{
			null!,
			createPlayerVoteArea(1, amDead: false, didVote: true),
		};

		// Act
		bool result = MeetingHudCheckForEndVotingPatch.IsAllPlayerVoted(states);

		// Assert
		Assert.True(result);
	}
}
