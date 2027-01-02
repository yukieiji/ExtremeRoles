using System;
using System.Collections;
using System.Reflection;
using ExtremeRoles.Module.Event;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.SystemType.Roles;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class InvisibleSystemTests : IDisposable
{
	private static readonly FieldInfo eventManagerInstanceField = typeof(EventManager)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly object? previousEventManager;
	private readonly MockMessageWriterGetHelper? previousWriterGet;
	private readonly MockMessageReaderGetHelper? previousReaderGet;
	private readonly InnerNet.MockMessageExtensionsWriteNetObjectHelper? previousWriteNetObj;

	public InvisibleSystemTests()
	{
		this.previousEventManager = eventManagerInstanceField.GetValue(null);
		this.previousWriterGet = MockMessageWriterGetHelper.Instance;
		this.previousReaderGet = MockMessageReaderGetHelper.Instance;
		this.previousWriteNetObj = InnerNet.MockMessageExtensionsWriteNetObjectHelper.Instance;

		eventManagerInstanceField.SetValue(null, new EventManager());
		PlayerCache.RemovePlayerControl(_ => true);
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupObjectImplicitHelpers();
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();
		MockSetupHelper.SetupPlayerControlMocks();
	}

	public void Dispose()
	{
		eventManagerInstanceField.SetValue(null, this.previousEventManager);
		PlayerCache.RemovePlayerControl(_ => true);
		MockMessageWriterGetHelper.Instance = this.previousWriterGet!;
		MockMessageReaderGetHelper.Instance = this.previousReaderGet!;
		InnerNet.MockMessageExtensionsWriteNetObjectHelper.Instance = this.previousWriteNetObj!;
	}

	private static int GetSavedAlphasCount(InvisibleSystem system)
	{
		var field = typeof(InvisibleSystem).GetField("savedAlphas", BindingFlags.NonPublic | BindingFlags.Instance);
		if (field?.GetValue(system) is IDictionary dict)
		{
			return dict.Count;
		}
		return 0;
	}

	[Fact]
	public void UpdateSystem_WhenPlayerNotFound_DoesNotAddSavedAlphas()
	{
		// Arrange
		var system = new InvisibleSystem();
		var p1 = new Mock<PlayerControl>(IntPtr.Zero);
		p1.SetupGet(p => p.PlayerId).Returns((byte)1);

		var reader = new Mock<MessageReader>();
		reader.SetupSequence(r => r.ReadByte()).Returns((byte)99);
		reader.Setup(r => r.ReadBoolean()).Returns(true);

		// Act
		system.UpdateSystem(p1.Object, reader.Object);

		// Assert
		Assert.Equal(0, GetSavedAlphasCount(system));
	}

	[Fact]
	public void UpdateNameText_WhenSavedAlphasEmpty_ReturnsOriginalColor()
	{
		// Arrange
		var system = new InvisibleSystem();
		var targetMock = new Mock<PlayerControl>(IntPtr.Zero);
		targetMock.SetupGet(p => p.PlayerId).Returns((byte)2);

		var originalColor = Color.white;

		// Act
		var result = system.UpdateNameText(targetMock.Object, originalColor);

		// Assert
		Assert.Equal(originalColor, result);
	}

	[Fact]
	public void Reset_WhenMeetingStartAndEmpty_DoesNotThrow()
	{
		// Arrange
		var system = new InvisibleSystem();

		// Act
		system.Reset(ResetTiming.MeetingStart, null);

		// Assert
		Assert.Equal(0, GetSavedAlphasCount(system));
	}

	[Fact]
	public void SetInvisible_TriggersRpcUpdateSystem()
	{
		// Arrange
		var system = new InvisibleSystem();
		var mockWriter = new Mock<MessageWriter>(IntPtr.Zero);
		var mockClient = MockSetupHelper.SetupAmongUsClientMock();
		mockClient.Invocations.Clear();
		mockClient.SetupGet(c => c.AmHost).Returns(true);
		mockClient.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(mockWriter.Object);

		var mockWriterGet = new Mock<MockMessageWriterGetHelper>();
		mockWriterGet.Setup(h => h.Invoke(It.IsAny<SendOption>())).Returns(mockWriter.Object);
		MockMessageWriterGetHelper.Instance = mockWriterGet.Object;

		var mockReaderGet = new Mock<MockMessageReaderGetHelper>();
		mockReaderGet.Setup(h => h.Invoke(It.IsAny<Il2CppStructArray<byte>>()))
			.Returns(() => new Mock<MessageReader>().Object);
		MockMessageReaderGetHelper.Instance = mockReaderGet.Object;

		var mockWriteNetObj = new Mock<InnerNet.MockMessageExtensionsWriteNetObjectHelper>();
		mockWriteNetObj.Setup(w => w.Invoke(It.IsAny<MessageWriter>(), It.IsAny<InnerNet.InnerNetObject>()));
		InnerNet.MockMessageExtensionsWriteNetObjectHelper.Instance = mockWriteNetObj.Object;

		// Act
		system.SetInvisible(1, true);

		// Assert
		mockClient.Verify(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()), Times.Once);
	}
}
