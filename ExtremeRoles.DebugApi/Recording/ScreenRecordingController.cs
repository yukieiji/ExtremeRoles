using System;
using System.Buffers;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal interface IScreenRecordingController : IDisposable
{
	RecordingState State { get; }
	RecordingStatusSnapshot GetStatus();
	RecordingControlResult Start(string? directoryOverride);
	RecordingControlResult Stop();
	RecordingControlResult Toggle(string? directoryOverride);
	bool ShouldCaptureFrame(double nowSeconds);
	bool TryGetTargetResolution(out int width, out int height);
	byte[] RentFrameBuffer(int byteLength);
	void ReturnFrameBuffer(byte[] buffer);
	void EnqueueCapturedFrame(byte[] rentedBuffer, int byteLength, int width, int height);
}

internal sealed class ScreenRecordingController(
	IDebugApiSettings settings,
	IRecordPathResolver pathResolver,
	IVideoFrameWriterFactory writerFactory,
	IDebugApiLogger logger) : IScreenRecordingController
{
	public const int DefaultFps = 20;
	public const int MaxQueuedFrames = 4;

	private readonly IDebugApiSettings settings = settings;
	private readonly IRecordPathResolver pathResolver = pathResolver;
	private readonly IVideoFrameWriterFactory writerFactory = writerFactory;
	private readonly IDebugApiLogger logger = logger;
	private readonly object syncLock = new();

	private RecordingSession? activeSession;
	private double nextCaptureTimeSeconds;
	private string? lastOutputPath;
	private int lastWidth;
	private int lastHeight;
	private int lastFramesWritten;
	private int lastDroppedFrames;
	private double lastElapsedSeconds;
	private string? lastError;
	private bool disposed;

	public RecordingState State
	{
		get
		{
			lock (this.syncLock)
			{
				return this.resolveStateLocked();
			}
		}
	}

	public RecordingStatusSnapshot GetStatus()
	{
		lock (this.syncLock)
		{
			return this.createSnapshotLocked();
		}
	}

	public RecordingControlResult Start(string? directoryOverride)
	{
		RecordingSession? failedToCleanup = null;
		RecordingControlResult result;

		lock (this.syncLock)
		{
			if (this.disposed)
			{
				return new RecordingControlResult(
					false,
					"Recorder has been disposed.",
					string.Empty,
					this.createSnapshotLocked());
			}

			if (this.activeSession is not null && !this.activeSession.HasFailed)
			{
				return new RecordingControlResult(
					false,
					"Recording is already active.",
					string.Empty,
					this.createSnapshotLocked());
			}

			if (this.activeSession is not null && this.activeSession.HasFailed)
			{
				failedToCleanup = this.activeSession;
				this.activeSession = null;
				this.recordCompletedSessionLocked(failedToCleanup);
			}

			result = this.startNewSessionLocked(directoryOverride);
		}

		if (failedToCleanup is not null)
		{
			failedToCleanup.CompleteAndWait();
		}

		return result;
	}

	public RecordingControlResult Stop()
	{
		RecordingSession? sessionToStop;
		lock (this.syncLock)
		{
			sessionToStop = this.activeSession;
			if (sessionToStop is null)
			{
				return new RecordingControlResult(
					false,
					"Recording is not active.",
					string.Empty,
					this.createSnapshotLocked());
			}

			this.activeSession = null;
		}

		return this.completeStoppedSession(sessionToStop);
	}

	public RecordingControlResult Toggle(string? directoryOverride)
	{
		RecordingSession? sessionToStop = null;
		RecordingSession? failedToCleanup = null;
		RecordingControlResult? startResult = null;

		lock (this.syncLock)
		{
			if (this.disposed)
			{
				return new RecordingControlResult(
					false,
					"Recorder has been disposed.",
					string.Empty,
					this.createSnapshotLocked());
			}

			if (this.activeSession is not null && !this.activeSession.HasFailed)
			{
				sessionToStop = this.activeSession;
				this.activeSession = null;
			}
			else
			{
				if (this.activeSession is not null && this.activeSession.HasFailed)
				{
					failedToCleanup = this.activeSession;
					this.activeSession = null;
					this.recordCompletedSessionLocked(failedToCleanup);
				}

				startResult = this.startNewSessionLocked(directoryOverride);
			}
		}

		if (failedToCleanup is not null)
		{
			failedToCleanup.CompleteAndWait();
		}

		if (sessionToStop is not null)
		{
			return this.completeStoppedSession(sessionToStop);
		}

		return startResult!.Value;
	}

	public bool ShouldCaptureFrame(double nowSeconds)
	{
		lock (this.syncLock)
		{
			if (this.activeSession is null || this.activeSession.HasFailed)
			{
				return false;
			}

			if (nowSeconds < this.nextCaptureTimeSeconds)
			{
				return false;
			}

			double interval = 1.0 / DefaultFps;
			if (this.nextCaptureTimeSeconds <= 0.0 || nowSeconds - this.nextCaptureTimeSeconds > interval)
			{
				this.nextCaptureTimeSeconds = nowSeconds + interval;
			}
			else
			{
				this.nextCaptureTimeSeconds += interval;
			}

			return true;
		}
	}

	public bool TryGetTargetResolution(out int width, out int height)
	{
		lock (this.syncLock)
		{
			if (this.activeSession is not null)
			{
				int sessionWidth = this.activeSession.Width;
				int sessionHeight = this.activeSession.Height;
				if (sessionWidth > 0 && sessionHeight > 0)
				{
					width = sessionWidth;
					height = sessionHeight;
					return true;
				}
			}

			width = 0;
			height = 0;
			return false;
		}
	}

	public byte[] RentFrameBuffer(int byteLength)
	{
		return ArrayPool<byte>.Shared.Rent(byteLength);
	}

	public void ReturnFrameBuffer(byte[] buffer)
	{
		ArrayPool<byte>.Shared.Return(buffer);
	}

	public void EnqueueCapturedFrame(byte[] rentedBuffer, int byteLength, int width, int height)
	{
		if (byteLength <= 0 || rentedBuffer.Length < byteLength || width <= 0 || height <= 0)
		{
			ArrayPool<byte>.Shared.Return(rentedBuffer);
			return;
		}

		RecordingSession? session;
		lock (this.syncLock)
		{
			session = this.activeSession;
		}

		if (session is null)
		{
			ArrayPool<byte>.Shared.Return(rentedBuffer);
			return;
		}

		session.TryEnqueue(rentedBuffer, byteLength, width, height);
	}

	public void Dispose()
	{
		RecordingSession? sessionToStop;
		lock (this.syncLock)
		{
			if (this.disposed)
			{
				return;
			}

			this.disposed = true;
			sessionToStop = this.activeSession;
			this.activeSession = null;
		}

		if (sessionToStop is not null)
		{
			sessionToStop.CompleteAndWait();
			lock (this.syncLock)
			{
				this.recordCompletedSessionLocked(sessionToStop);
			}
		}
	}

	private RecordingControlResult startNewSessionLocked(string? directoryOverride)
	{
		string? targetDirectory = string.IsNullOrWhiteSpace(directoryOverride)
			? this.settings.RecordPath
			: directoryOverride;

		RecordPathResolution resolution = this.pathResolver.Resolve(targetDirectory);
		if (!resolution.Ok)
		{
			this.lastError = resolution.Error;
			return new RecordingControlResult(
				false,
				resolution.Error,
				string.Empty,
				this.createSnapshotLocked());
		}

		this.lastError = null;
		this.nextCaptureTimeSeconds = 0.0;
		this.activeSession = new RecordingSession(
			resolution.Path,
			DefaultFps,
			MaxQueuedFrames,
			this.writerFactory,
			this.logger);

		this.logger.LogInfo($"Screen recording started: {resolution.Path}");
		return new RecordingControlResult(
			true,
			null,
			"Recording started.",
			this.createSnapshotLocked());
	}

	private RecordingControlResult completeStoppedSession(RecordingSession sessionToStop)
	{
		sessionToStop.CompleteAndWait();

		lock (this.syncLock)
		{
			this.recordCompletedSessionLocked(sessionToStop);
			this.logger.LogInfo(
				$"Screen recording stopped: {sessionToStop.OutputPath} (frames={sessionToStop.FramesWritten}, dropped={sessionToStop.DroppedFrames})");

			if (sessionToStop.HasFailed)
			{
				return new RecordingControlResult(
					false,
					sessionToStop.Error ?? "Recording failed.",
					string.Empty,
					this.createSnapshotLocked());
			}

			return new RecordingControlResult(
				true,
				null,
				"Recording stopped.",
				this.createSnapshotLocked());
		}
	}

	private void recordCompletedSessionLocked(RecordingSession session)
	{
		this.lastOutputPath = session.OutputPath;
		this.lastWidth = session.Width;
		this.lastHeight = session.Height;
		this.lastFramesWritten = session.FramesWritten;
		this.lastDroppedFrames = session.DroppedFrames;
		this.lastElapsedSeconds = session.Stopwatch.Elapsed.TotalSeconds;
		if (!string.IsNullOrWhiteSpace(session.Error))
		{
			this.lastError = session.Error;
		}
	}

	private RecordingState resolveStateLocked()
	{
		if (this.activeSession is not null)
		{
			return this.activeSession.HasFailed
				? RecordingState.Failed
				: RecordingState.Recording;
		}

		return string.IsNullOrWhiteSpace(this.lastError)
			? RecordingState.Idle
			: RecordingState.Failed;
	}

	private RecordingStatusSnapshot createSnapshotLocked()
	{
		RecordingState state = this.resolveStateLocked();
		if (this.activeSession is not null)
		{
			return new RecordingStatusSnapshot(
				state,
				this.activeSession.OutputPath,
				this.settings.RecordPath,
				DefaultFps,
				this.activeSession.Width,
				this.activeSession.Height,
				this.activeSession.FramesWritten,
				this.activeSession.DroppedFrames,
				this.activeSession.Stopwatch.Elapsed.TotalSeconds,
				this.activeSession.Error ?? this.lastError);
		}

		return new RecordingStatusSnapshot(
			state,
			this.lastOutputPath,
			this.settings.RecordPath,
			DefaultFps,
			this.lastWidth,
			this.lastHeight,
			this.lastFramesWritten,
			this.lastDroppedFrames,
			this.lastElapsedSeconds,
			this.lastError);
	}
}
