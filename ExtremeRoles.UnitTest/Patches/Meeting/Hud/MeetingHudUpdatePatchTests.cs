using System;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Patches.Meeting.Hud;

namespace ExtremeRoles.UnitTest.Patches.Meeting.Hud;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MeetingHudUpdatePatchTests : IDisposable
{
	public MeetingHudUpdatePatchTests()
	{
		resetState();
	}

	public void Dispose()
	{
		resetState();
	}

	private static void resetState()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();

		var mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)2);
		var mockData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockData.SetupGet(d => d.IsDead).Returns(false);
		mockData.SetupGet(d => d.Disconnected).Returns(false);
		mockLocalPlayer.SetupGet(p => p.Data).Returns(mockData.Object);
	}

	private static (MeetingHud hud, Mock<GameObject> mockSkipGo) createMockMeetingHud()
	{
		var mockSkipGo = new Mock<GameObject>(IntPtr.Zero);
		var mockSkipButton = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockSkipButton.SetupGet(b => b.gameObject).Returns(mockSkipGo.Object);

		var mockHud = new Mock<MeetingHud>(IntPtr.Zero);
		mockHud.SetupGet(h => h.SkipVoteButton).Returns(mockSkipButton.Object);

		return (mockHud.Object, mockSkipGo);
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
	public void UpdateNormalMeetingButtons_WhenBlackmailed_HidesSkipButtonAndDoesNotInitRaiseHandButton()
	{
		// Arrange
		addBlackmail(1, 2);
		var raiseHand = RaiseHandSystem.Get();
		var (hud, mockSkipGo) = createMockMeetingHud();

		// Act
		MeetingHudUpdatePatch.UpdateNormalMeetingButtons(hud);

		// Assert
		mockSkipGo.Verify(g => g.SetActive(false), Times.Once);
		Assert.False(raiseHand.IsInit);
	}

	[Fact]
	public void UpdateNormalMeetingButtons_WhenMonikaTrash_HidesSkipButtonAndDoesNotInitRaiseHandButton()
	{
		// Arrange
		addMonikaTrash(2);
		var raiseHand = RaiseHandSystem.Get();
		var (hud, mockSkipGo) = createMockMeetingHud();

		// Act
		MeetingHudUpdatePatch.UpdateNormalMeetingButtons(hud);

		// Assert
		mockSkipGo.Verify(g => g.SetActive(false), Times.Once);
		Assert.False(raiseHand.IsInit);
	}

	[Fact]
	public void UpdateNormalMeetingButtons_WhenNotBlocked_DoesNotHideSkipButton()
	{
		// Arrange
		var (hud, mockSkipGo) = createMockMeetingHud();

		// Act
		MeetingHudUpdatePatch.UpdateNormalMeetingButtons(hud);

		// Assert
		mockSkipGo.Verify(g => g.SetActive(false), Times.Never);
	}
}
