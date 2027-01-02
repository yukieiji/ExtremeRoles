using System;
using System.Threading;

using Moq;
using Xunit;

using ExtremeRoles.DebugApi.Recording;
using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.UnitTest.Recording;

public sealed class ScreenRecordingControllerTests
{
	private static (ScreenRecordingController Controller, Mock<IVideoFrameWriterFactory> Factory, Mock<IVideoFrameWriter> Writer, Mock<IDebugApiLogger> Logger, Mock<IRecordPathResolver> Resolver) createSut(
		string configuredRecordPath,
		string resolvedOutputPath)
	{
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(configuredRecordPath);

		var resolverMock = new Mock<IRecordPathResolver>();
		resolverMock
			.Setup(x => x.Resolve(It.IsAny<string?>()))
			.Returns(new RecordPathResolution(true, resolvedOutputPath, string.Empty));

		var writerMock = new Mock<IVideoFrameWriter>();
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		factoryMock
			.Setup(x => x.Create(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
			.Returns(writerMock.Object);

		var loggerMock = new Mock<IDebugApiLogger>();
		var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);

		return (controller, factoryMock, writerMock, loggerMock, resolverMock);
	}

	[Fact]
	public void Start_WhenPathResolverFails_ReturnsErrorAndSetsFailedState()
	{
		// Arrange
		var (controller, _, _, _, resolverMock) = createSut(string.Empty, string.Empty);
		resolverMock
			.Setup(x => x.Resolve(string.Empty))
			.Returns(new RecordPathResolution(false, string.Empty, "RecordPath is not configured."));
		using var _ = controller;

		// Act
		RecordingControlResult result = controller.Start(null);
		RecordingState actualState = controller.State;

		// Assert
		Assert.False(result.Ok);
		Assert.Equal("RecordPath is not configured.", result.Error);
		Assert.Equal(RecordingState.Failed, actualState);
	}

	[Fact]
	public void Start_WithDirectoryOverride_PassesOverrideToResolver()
	{
		// Arrange
		var (controller, _, _, _, resolverMock) = createSut(@"F:\video\default", @"F:\video\override\out.mp4");
		using var _ = controller;

		// Act
		RecordingControlResult result = controller.Start(@"F:\video\override");

		// Assert
		Assert.True(result.Ok);
		resolverMock.Verify(x => x.Resolve(@"F:\video\override"), Times.Once);
	}

	[Fact]
	public void Stop_AfterFramesEnqueued_WritesFramesAndFinalizesVideo()
	{
		// Arrange
		var (controller, _, writerMock, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);

		// Act
		RecordingControlResult stopResult = controller.Stop();
		RecordingState actualState = controller.State;

		// Assert
		Assert.True(stopResult.Ok);
		Assert.Equal(RecordingState.Idle, actualState);
		Assert.Equal(2, stopResult.Status.FramesWritten);
		Assert.Equal(2, stopResult.Status.Width);
		Assert.Equal(2, stopResult.Status.Height);
		writerMock.Verify(x => x.WriteFrame(It.IsAny<byte[]>(), 16), Times.Exactly(2));
		writerMock.Verify(x => x.FinalizeVideo(), Times.Once);
		writerMock.Verify(x => x.Dispose(), Times.Once);
	}

	[Fact]
	public void Stop_WhenFinalizeVideoThrows_ReturnsFailureAndFailedState()
	{
		// Arrange
		var (controller, _, writerMock, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		writerMock.Setup(x => x.FinalizeVideo()).Throws(new TimeoutException("finalize timeout"));
		using var _ = controller;
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);

		// Act
		RecordingControlResult stopResult = controller.Stop();
		RecordingState actualState = controller.State;

		// Assert
		Assert.False(stopResult.Ok);
		Assert.Equal("finalize timeout", stopResult.Error);
		Assert.Equal(RecordingState.Failed, actualState);
	}

	[Fact]
	public void Start_WhenAlreadyRecording_ReturnsError()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);

		// Act
		RecordingControlResult secondStart = controller.Start(null);
		RecordingState actualState = controller.State;

		// Assert
		Assert.False(secondStart.Ok);
		Assert.Equal("Recording is already active.", secondStart.Error);
		Assert.Equal(RecordingState.Recording, actualState);
	}

	[Fact]
	public void Start_AfterWorkerFailure_CleansUpFailedSessionAndStartsNewSession()
	{
		// Arrange
		var workerFailed = new ManualResetEventSlim(false);
		var (controller, factoryMock, writerMock, loggerMock, _) = createSut(
			@"F:\video\AmongUS_E2E",
			@"F:\video\AmongUS_E2E\out.mp4");
		int createCount = 0;
		factoryMock
			.Setup(x => x.Create(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
			.Returns(() =>
			{
				createCount++;
				if (createCount == 1)
				{
					throw new InvalidOperationException("first failed");
				}

				return writerMock.Object;
			});
		loggerMock
			.Setup(x => x.LogError(It.IsAny<string>()))
			.Callback(() => workerFailed.Set());
		using var _ = controller;
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);
		workerFailed.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

		// Act
		RecordingControlResult restartResult = controller.Start(null);
		RecordingState actualState = controller.State;

		// Assert
		Assert.True(restartResult.Ok);
		Assert.Equal(RecordingState.Recording, actualState);
	}

	[Fact]
	public void Stop_WhenNotRecording_ReturnsError()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(string.Empty, string.Empty);
		using var _ = controller;

		// Act
		RecordingControlResult result = controller.Stop();

		// Assert
		Assert.False(result.Ok);
		Assert.Equal("Recording is not active.", result.Error);
	}

	[Fact]
	public void Toggle_WhenIdle_StartsRecording()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\a.mp4");
		using var _ = controller;

		// Act
		RecordingControlResult result = controller.Toggle(@"F:\video\override");
		RecordingState actualState = controller.State;

		// Assert
		Assert.True(result.Ok);
		Assert.Equal(RecordingState.Recording, actualState);
	}

	[Fact]
	public void Toggle_WhenRecording_StopsRecording()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\a.mp4");
		using var _ = controller;
		controller.Start(null);

		// Act
		RecordingControlResult result = controller.Toggle(null);
		RecordingState actualState = controller.State;

		// Assert
		Assert.True(result.Ok);
		Assert.Equal(RecordingState.Idle, actualState);
	}

	[Fact]
	public void ShouldCaptureFrame_WhenIdle_ReturnsFalse()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;

		// Act
		bool result = controller.ShouldCaptureFrame(1.0);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void ShouldCaptureFrame_WhenFirstFrameAfterStart_ReturnsTrue()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);

		// Act
		bool result = controller.ShouldCaptureFrame(1.0);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void ShouldCaptureFrame_WhenCalledBeforeIntervalElapses_ReturnsFalse()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);
		controller.ShouldCaptureFrame(1.0);

		// Act
		bool result = controller.ShouldCaptureFrame(1.01);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void ShouldCaptureFrame_WhenCalledAfterIntervalElapses_ReturnsTrue()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);
		controller.ShouldCaptureFrame(1.0);

		// Act
		bool result = controller.ShouldCaptureFrame(1.06);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void EnqueueCapturedFrame_WhenWorkerThrows_RecordsLastErrorAndMarksFailed()
	{
		// Arrange
		var workerFailed = new ManualResetEventSlim(false);
		var (controller, factoryMock, _, loggerMock, _) = createSut(
			@"F:\video\AmongUS_E2E",
			@"F:\video\AmongUS_E2E\out.mp4");
		factoryMock
			.Setup(x => x.Create(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
			.Throws(new InvalidOperationException("ffmpeg not found"));
		loggerMock
			.Setup(x => x.LogError(It.IsAny<string>()))
			.Callback(() => workerFailed.Set());
		using var _ = controller;
		controller.Start(null);

		// Act
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);
		bool signaled = workerFailed.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
		RecordingState actualState = controller.State;
		RecordingStatusSnapshot status = controller.GetStatus();

		// Assert
		Assert.True(signaled);
		Assert.Equal(RecordingState.Failed, actualState);
		Assert.Equal("ffmpeg not found", status.LastError);
	}

	[Fact]
	public void EnqueueCapturedFrame_WhenByteLengthDoesNotMatchDimensions_DropsFrame()
	{
		// Arrange
		var (controller, _, writerMock, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(4), 4, 2, 2);

		// Act
		RecordingControlResult stopResult = controller.Stop();

		// Assert
		Assert.Equal(0, stopResult.Status.FramesWritten);
		Assert.Equal(1, stopResult.Status.DroppedFrames);
		writerMock.Verify(x => x.WriteFrame(It.IsAny<byte[]>(), It.IsAny<int>()), Times.Never);
	}

	[Theory]
	[InlineData(0, 2, 2)]
	[InlineData(16, 0, 2)]
	[InlineData(16, 2, 0)]
	public void EnqueueCapturedFrame_WhenArgumentsInvalid_DoesNotWriteFrame(int byteLength, int width, int height)
	{
		// Arrange
		var (controller, _, writerMock, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), byteLength, width, height);

		// Act
		RecordingControlResult stopResult = controller.Stop();

		// Assert
		Assert.Equal(0, stopResult.Status.FramesWritten);
		writerMock.Verify(x => x.WriteFrame(It.IsAny<byte[]>(), It.IsAny<int>()), Times.Never);
	}

	[Fact]
	public void EnqueueCapturedFrame_WhenQueueIsFull_DropsOverflowFrames()
	{
		// Arrange
		var workerStarted = new ManualResetEventSlim(false);
		var releaseWorker = new ManualResetEventSlim(false);
		var (controller, _, writerMock, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		writerMock
			.Setup(x => x.WriteFrame(It.IsAny<byte[]>(), It.IsAny<int>()))
			.Callback(() =>
			{
				workerStarted.Set();
				releaseWorker.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
			});
		using var _ = controller;
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);
		workerStarted.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

		for (int i = 0; i < ScreenRecordingController.MaxQueuedFrames + 3; i++)
		{
			controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);
		}

		// Act
		RecordingStatusSnapshot statusDuringOverflow = controller.GetStatus();
		releaseWorker.Set();
		controller.Stop();

		// Assert
		Assert.True(statusDuringOverflow.DroppedFrames > 0);
	}

	[Fact]
	public void TryGetTargetResolution_BeforeFirstFrame_ReturnsFalse()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);

		// Act
		bool result = controller.TryGetTargetResolution(out int width, out int height);

		// Assert
		Assert.False(result);
		Assert.Equal(0, width);
		Assert.Equal(0, height);
	}

	[Fact]
	public void TryGetTargetResolution_AfterFirstFrame_ReturnsTrueWithDimensions()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		using var _ = controller;
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);

		// Act
		bool result = controller.TryGetTargetResolution(out int width, out int height);

		// Assert
		Assert.True(result);
		Assert.Equal(2, width);
		Assert.Equal(2, height);
	}

	[Fact]
	public void Dispose_WhileRecording_FinalizesVideoAndIsIdempotent()
	{
		// Arrange
		var (controller, _, writerMock, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(16), 16, 2, 2);

		// Act
		controller.Dispose();
		controller.Dispose();

		// Assert
		writerMock.Verify(x => x.FinalizeVideo(), Times.Once);
		writerMock.Verify(x => x.Dispose(), Times.Once);
	}

	[Fact]
	public void Start_AfterDispose_ReturnsError()
	{
		// Arrange
		var (controller, _, _, _, _) = createSut(@"F:\video\AmongUS_E2E", @"F:\video\AmongUS_E2E\out.mp4");
		controller.Dispose();

		// Act
		RecordingControlResult result = controller.Start(null);

		// Assert
		Assert.False(result.Ok);
		Assert.Equal("Recorder has been disposed.", result.Error);
	}
}
