using System;
using System.Threading;

using Moq;
using Xunit;

using ExtremeRoles.DebugApi.Recording;
using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.UnitTest.Recording;

public sealed class ScreenRecordingControllerTests
{
	[Fact]
	public void Start_WhenPathResolverFails_ReturnsErrorAndDoesNotRecord()
	{
		// Arrange
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(string.Empty);
		var resolverMock = new Mock<IRecordPathResolver>();
		resolverMock
			.Setup(x => x.Resolve(string.Empty))
			.Returns(new RecordPathResolution(false, string.Empty, "RecordPath is not configured."));
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		var loggerMock = new Mock<IDebugApiLogger>();

		using var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);

		// Act
		RecordingControlResult result = controller.Start(null);

		// Assert
		Assert.False(result.Ok);
		Assert.Equal("RecordPath is not configured.", result.Error);
		Assert.Equal(RecordingState.Failed, controller.State);
	}

	[Fact]
	public void Start_EnqueueFrames_AndStop_WritesFramesAndFinalizesVideo()
	{
		// Arrange
		string outputPath = @"F:\video\AmongUS_E2E\20261226_153045_57700.mp4";
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(@"F:\video\AmongUS_E2E");
		var resolverMock = new Mock<IRecordPathResolver>();
		resolverMock
			.Setup(x => x.Resolve(@"F:\video\AmongUS_E2E"))
			.Returns(new RecordPathResolution(true, outputPath, string.Empty));

		var writerMock = new Mock<IVideoFrameWriter>();
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		factoryMock
			.Setup(x => x.Create(outputPath, 640, 360, ScreenRecordingController.DefaultFps))
			.Returns(writerMock.Object);
		var loggerMock = new Mock<IDebugApiLogger>();

		using var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);

		// Act
		RecordingControlResult startResult = controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(4), 4, 640, 360);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(4), 4, 640, 360);
		RecordingControlResult stopResult = controller.Stop();

		// Assert
		Assert.True(startResult.Ok);
		Assert.True(stopResult.Ok);
		Assert.Equal(RecordingState.Idle, controller.State);
		Assert.Equal(2, stopResult.Status.FramesWritten);
		Assert.Equal(640, stopResult.Status.Width);
		Assert.Equal(360, stopResult.Status.Height);
		writerMock.Verify(x => x.WriteFrame(It.IsAny<byte[]>(), 4), Times.Exactly(2));
		writerMock.Verify(x => x.FinalizeVideo(), Times.Once);
		writerMock.Verify(x => x.Dispose(), Times.Once);
	}

	[Fact]
	public void Start_WhenAlreadyRecording_ReturnsError()
	{
		// Arrange
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(@"F:\video\AmongUS_E2E");
		var resolverMock = new Mock<IRecordPathResolver>();
		resolverMock
			.Setup(x => x.Resolve(@"F:\video\AmongUS_E2E"))
			.Returns(new RecordPathResolution(true, @"F:\video\AmongUS_E2E\out.mp4", string.Empty));
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		var loggerMock = new Mock<IDebugApiLogger>();

		using var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);
		controller.Start(null);

		// Act
		RecordingControlResult secondStart = controller.Start(null);

		// Assert
		Assert.False(secondStart.Ok);
		Assert.Equal("Recording is already active.", secondStart.Error);
		Assert.Equal(RecordingState.Recording, controller.State);
	}

	[Fact]
	public void Stop_WhenNotRecording_ReturnsError()
	{
		// Arrange
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(string.Empty);
		var resolverMock = new Mock<IRecordPathResolver>();
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		var loggerMock = new Mock<IDebugApiLogger>();

		using var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);

		// Act
		RecordingControlResult result = controller.Stop();

		// Assert
		Assert.False(result.Ok);
		Assert.Equal("Recording is not active.", result.Error);
	}

	[Fact]
	public void Toggle_StartsWhenIdleAndStopsWhenRecording()
	{
		// Arrange
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(@"F:\video\AmongUS_E2E");
		var resolverMock = new Mock<IRecordPathResolver>();
		resolverMock
			.Setup(x => x.Resolve(@"F:\video\override"))
			.Returns(new RecordPathResolution(true, @"F:\video\override\a.mp4", string.Empty));
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		var loggerMock = new Mock<IDebugApiLogger>();

		using var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);

		// Act
		RecordingControlResult firstToggle = controller.Toggle(@"F:\video\override");
		RecordingState stateAfterFirst = controller.State;
		RecordingControlResult secondToggle = controller.Toggle(null);
		RecordingState stateAfterSecond = controller.State;

		// Assert
		Assert.True(firstToggle.Ok);
		Assert.Equal(RecordingState.Recording, stateAfterFirst);
		Assert.True(secondToggle.Ok);
		Assert.Equal(RecordingState.Idle, stateAfterSecond);
	}

	[Fact]
	public void ShouldCaptureFrame_RespectsRecordingStateAndFpsInterval()
	{
		// Arrange
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(@"F:\video\AmongUS_E2E");
		var resolverMock = new Mock<IRecordPathResolver>();
		resolverMock
			.Setup(x => x.Resolve(@"F:\video\AmongUS_E2E"))
			.Returns(new RecordPathResolution(true, @"F:\video\AmongUS_E2E\out.mp4", string.Empty));
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		var loggerMock = new Mock<IDebugApiLogger>();

		using var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);

		// Act
		bool whenIdle = controller.ShouldCaptureFrame(1.0);
		controller.Start(null);
		bool firstFrame = controller.ShouldCaptureFrame(1.0);
		bool tooSoon = controller.ShouldCaptureFrame(1.01);
		bool afterInterval = controller.ShouldCaptureFrame(1.06);

		// Assert
		Assert.False(whenIdle);
		Assert.True(firstFrame);
		Assert.False(tooSoon);
		Assert.True(afterInterval);
	}

	[Fact]
	public void EnqueueCapturedFrame_WhenWorkerThrows_RecordsLastErrorAndMarksNotRecording()
	{
		// Arrange
		var workerFailed = new ManualResetEventSlim(false);
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(@"F:\video\AmongUS_E2E");
		var resolverMock = new Mock<IRecordPathResolver>();
		resolverMock
			.Setup(x => x.Resolve(@"F:\video\AmongUS_E2E"))
			.Returns(new RecordPathResolution(true, @"F:\video\AmongUS_E2E\out.mp4", string.Empty));
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		factoryMock
			.Setup(x => x.Create(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
			.Throws(new InvalidOperationException("ffmpeg not found"));
		var loggerMock = new Mock<IDebugApiLogger>();
		loggerMock
			.Setup(x => x.LogError(It.IsAny<string>()))
			.Callback(() => workerFailed.Set());

		using var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);

		// Act
		controller.Start(null);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(4), 4, 640, 360);
		bool signaled = workerFailed.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
		RecordingStatusSnapshot status = controller.GetStatus();

		// Assert
		Assert.True(signaled);
		Assert.Equal(RecordingState.Failed, controller.State);
		Assert.Equal("ffmpeg not found", status.LastError);
	}

	[Fact]
	public void TryGetTargetResolution_ReturnsFalseBeforeFirstFrameAndTrueAfter()
	{
		// Arrange
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(@"F:\video\AmongUS_E2E");
		var resolverMock = new Mock<IRecordPathResolver>();
		resolverMock
			.Setup(x => x.Resolve(@"F:\video\AmongUS_E2E"))
			.Returns(new RecordPathResolution(true, @"F:\video\AmongUS_E2E\out.mp4", string.Empty));
		var writerMock = new Mock<IVideoFrameWriter>();
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		factoryMock
			.Setup(x => x.Create(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()))
			.Returns(writerMock.Object);
		var loggerMock = new Mock<IDebugApiLogger>();

		using var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);

		// Act
		controller.Start(null);
		bool beforeFrame = controller.TryGetTargetResolution(out int w1, out int h1);
		controller.EnqueueCapturedFrame(controller.RentFrameBuffer(4), 4, 1280, 720);
		bool afterFrame = controller.TryGetTargetResolution(out int w2, out int h2);

		// Assert
		Assert.False(beforeFrame);
		Assert.Equal(0, w1);
		Assert.Equal(0, h1);
		Assert.True(afterFrame);
		Assert.Equal(1280, w2);
		Assert.Equal(720, h2);
	}

	[Fact]
	public void Start_AfterDispose_ReturnsError()
	{
		// Arrange
		var settingsMock = new Mock<IDebugApiSettings>();
		settingsMock.SetupGet(x => x.RecordPath).Returns(@"F:\video\AmongUS_E2E");
		var resolverMock = new Mock<IRecordPathResolver>();
		var factoryMock = new Mock<IVideoFrameWriterFactory>();
		var loggerMock = new Mock<IDebugApiLogger>();

		var controller = new ScreenRecordingController(
			settingsMock.Object,
			resolverMock.Object,
			factoryMock.Object,
			loggerMock.Object);
		controller.Dispose();

		// Act
		RecordingControlResult result = controller.Start(null);

		// Assert
		Assert.False(result.Ok);
		Assert.Equal("Recorder has been disposed.", result.Error);
	}
}
