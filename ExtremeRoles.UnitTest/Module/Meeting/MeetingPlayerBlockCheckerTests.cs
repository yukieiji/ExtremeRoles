using System;
using System.Reflection;

using Hazel;
using Moq;
using Xunit;

using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;

namespace ExtremeRoles.UnitTest.Module.Meeting;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MeetingPlayerBlockCheckerTests : IDisposable
{
	private static readonly FieldInfo playerIdValueField = typeof(InnerNet.PlayerId).GetField("Value")!;

	private readonly InnerNet.MockPlayerIdop_ImplicitHelper? prevPlayerIdToByte;
	private readonly InnerNet.MockPlayerIdop_ImplicitHelper2? prevByteToPlayerId;

	public MeetingPlayerBlockCheckerTests()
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
	public void IsBlocked_Byte_WhenNoSystemRegistered_ReturnsFalse()
	{
		// Arrange
		byte playerId = 1;

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(playerId);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsBlocked_Byte_WhenMonikaTrashTarget_ReturnsTrue()
	{
		// Arrange
		byte targetId = 2;
		addMonikaTrash(targetId);

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(targetId);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsBlocked_Byte_WhenNotMonikaTrashTarget_ReturnsFalse()
	{
		// Arrange
		addMonikaTrash(2);

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(3);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsBlocked_Byte_WhenBlackmailedTarget_ReturnsTrue()
	{
		// Arrange
		byte targetId = 4;
		addBlackmail(1, targetId);

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(targetId);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsBlocked_Byte_WhenNotBlackmailedTarget_ReturnsFalse()
	{
		// Arrange
		addBlackmail(1, 4);

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(5);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsBlocked_Byte_WhenBothSystemsRegistered_ReturnsExpectedResults()
	{
		// Arrange
		addMonikaTrash(2);
		addBlackmail(1, 4);

		// Act
		bool isMonikaBlocked = MeetingPlayerBlockChecker.IsBlocked(2);
		bool isBlackmailBlocked = MeetingPlayerBlockChecker.IsBlocked(4);
		bool isNormalBlocked = MeetingPlayerBlockChecker.IsBlocked(6);

		// Assert
		Assert.True(isMonikaBlocked);
		Assert.True(isBlackmailBlocked);
		Assert.False(isNormalBlocked);
	}

	[Fact]
	public void IsBlocked_PlayerControl_WhenNull_ReturnsFalse()
	{
		// Arrange
		PlayerControl? player = null;

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(player);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsBlocked_PlayerControl_WhenBlackmailed_ReturnsTrue()
	{
		// Arrange
		addBlackmail(1, 7);
		var mockPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockPlayer.SetupGet(p => p.PlayerId).Returns((byte)7);

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(mockPlayer.Object);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsBlocked_PlayerControl_WhenNotBlocked_ReturnsFalse()
	{
		// Arrange
		addBlackmail(1, 7);
		var mockPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockPlayer.SetupGet(p => p.PlayerId).Returns((byte)8);

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(mockPlayer.Object);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsBlocked_PlayerVoteArea_WhenNull_ReturnsFalse()
	{
		// Arrange
		PlayerVoteArea? pva = null;

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(pva);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsBlocked_PlayerVoteArea_WhenBlackmailed_ReturnsTrue()
	{
		// Arrange
		addBlackmail(1, 9);
		var mockPva = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockPva.SetupGet(p => p.PlayerId).Returns((byte)9);

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(mockPva.Object);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsBlocked_PlayerVoteArea_WhenNotBlocked_ReturnsFalse()
	{
		// Arrange
		addBlackmail(1, 9);
		var mockPva = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockPva.SetupGet(p => p.PlayerId).Returns((byte)10);

		// Act
		bool result = MeetingPlayerBlockChecker.IsBlocked(mockPva.Object);

		// Assert
		Assert.False(result);
	}
}
