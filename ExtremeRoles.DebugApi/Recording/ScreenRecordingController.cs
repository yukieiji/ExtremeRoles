using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;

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

	private readonly record struct CapturedFrame(byte[] Buffer, int ByteLength, int Width, int Height);

	private sealed class RecordingSession
	{
		public string OutputPath { get; }
		public BlockingCollection<CapturedFrame> Queue { get; }
		public Stopwatch Stopwatch { get; }
		public Thread WorkerThread { get; }

		private int width;
		private int height;
		private int framesWritten;
		private int droppedFrames;
		private int failed;
		private string? error;

		public int Width => Volatile.Read(ref this.width);
		public int Height => Volatile.Read(ref this.height);
		public int FramesWritten => Volatile.Read(ref this.framesWritten);
		public int DroppedFrames => Volatile.Read(ref this.droppedFrames);
		public bool HasFailed => Volatile.Read(ref this.failed) != 0;
		public string? Error => Volatile.Read(ref this.error);

		public RecordingSession(
			string outputPath,
			IVideoFrameWriterFactory writerFactory,
			IDebugApiLogger logger)
		{
			this.OutputPath = outputPath;
			this.Queue = new BlockingCollection<CapturedFrame>(MaxQueuedFrames);
			this.Stopwatch = Stopwatch.StartNew();
			this.WorkerThread = new Thread(() => this.runWorker(writerFactory, logger))
			{
				IsBackground = true,
				Name = "ExR-DebugApi-Recorder",
			};
			this.WorkerThread.Start();
		}

		public bool TryEnqueue(byte[] rentedBuffer, int byteLength, int frameWidth, int frameHeight)
		{
			if (this.HasFailed || this.Queue.IsAddingCompleted)
			{
				ArrayPool<byte>.Shared.Return(rentedBuffer);
				return false;
			}

			if (this.Width == 0)
			{
				Interlocked.CompareExchange(ref this.width, frameWidth, 0);
				Interlocked.CompareExchange(ref this.height, frameHeight, 0);
			}

			try
			{
				if (this.Queue.TryAdd(new CapturedFrame(rentedBuffer, byteLength, frameWidth, frameHeight)))
				{
					return true;
				}
			}
			catch (InvalidOperationException)
			{
				ArrayPool<byte>.Shared.Return(rentedBuffer);
				return false;
			}

			ArrayPool<byte>.Shared.Return(rentedBuffer);
			Interlocked.Increment(ref this.droppedFrames);
			return false;
		}

		public void CompleteAndWait()
		{
			this.Queue.CompleteAdding();
			this.WorkerThread.Join(TimeSpan.FromSeconds(15));
			this.Stopwatch.Stop();
			this.returnRemainingBuffers();
			this.Queue.Dispose();
		}

		private void returnRemainingBuffers()
		{
			while (this.Queue.TryTake(out CapturedFrame remaining))
			{
				ArrayPool<byte>.Shared.Return(remaining.Buffer);
			}
		}

		private void runWorker(
			IVideoFrameWriterFactory writerFactory,
			IDebugApiLogger logger)
		{
			IVideoFrameWriter? writer = null;
			try
			{
				foreach (CapturedFrame frame in this.Queue.GetConsumingEnumerable())
				{
					try
					{
						if (writer is null)
						{
							writer = writerFactory.Create(this.OutputPath, frame.Width, frame.Height, DefaultFps);
						}

						writer.WriteFrame(frame.Buffer, frame.ByteLength);
						Interlocked.Increment(ref this.framesWritten);
					}
					finally
					{
						ArrayPool<byte>.Shared.Return(frame.Buffer);
					}
				}

				if (writer is not null)
				{
					writer.FinalizeVideo();
				}
			}
			catch (Exception ex)
			{
				Volatile.Write(ref this.error, ex.Message);
				Interlocked.Exchange(ref this.failed, 1);
				this.returnRemainingBuffers();
				logger.LogError($"Screen recording worker failed: {ex.Message}");
			}
			finally
			{
				if (writer is not null)
				{
					try
					{
						writer.Dispose();
					}
					catch (Exception ex)
					{
						logger.LogWarning($"Failed to dispose video writer: {ex.Message}");
					}
				}
			}
		}
	}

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
				this.detachFailedSessionLocked();
			}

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
				this.writerFactory,
				this.logger);

			this.logger.LogInfo($"Screen recording started: {resolution.Path}");
			return new RecordingControlResult(
				true,
				null,
				"Recording started.",
				this.createSnapshotLocked());
		}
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

		sessionToStop.CompleteAndWait();

		lock (this.syncLock)
		{
			this.recordCompletedSessionLocked(sessionToStop);
			this.logger.LogInfo(
				$"Screen recording stopped: {sessionToStop.OutputPath} (frames={sessionToStop.FramesWritten}, dropped={sessionToStop.DroppedFrames})");
			return new RecordingControlResult(
				true,
				null,
				"Recording stopped.",
				this.createSnapshotLocked());
		}
	}

	public RecordingControlResult Toggle(string? directoryOverride)
	{
		bool currentlyRecording;
		lock (this.syncLock)
		{
			currentlyRecording = this.activeSession is not null && !this.activeSession.HasFailed;
		}

		if (currentlyRecording)
		{
			return this.Stop();
		}

		return this.Start(directoryOverride);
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

			this.nextCaptureTimeSeconds = nowSeconds + (1.0 / DefaultFps);
			return true;
		}
	}

	public bool TryGetTargetResolution(out int width, out int height)
	{
		lock (this.syncLock)
		{
			if (this.activeSession is not null && this.activeSession.Width > 0 && this.activeSession.Height > 0)
			{
				width = this.activeSession.Width;
				height = this.activeSession.Height;
				return true;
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

	private void detachFailedSessionLocked()
	{
		RecordingSession? failedSession = this.activeSession;
		this.activeSession = null;
		if (failedSession is not null)
		{
			this.recordCompletedSessionLocked(failedSession);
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
