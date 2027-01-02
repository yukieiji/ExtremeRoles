using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal sealed class RecordingSession
{
	private readonly record struct CapturedFrame(byte[] Buffer, int ByteLength, int Width, int Height);

	public string OutputPath { get; }
	public Stopwatch Stopwatch { get; }

	private readonly BlockingCollection<CapturedFrame> queue;
	private readonly Thread workerThread;
	private readonly object sizeLock = new();
	private readonly int fps;

	private int width;
	private int height;
	private int framesWritten;
	private int droppedFrames;
	private int failed;
	private string? error;

	public int Width
	{
		get
		{
			lock (this.sizeLock)
			{
				return this.width;
			}
		}
	}

	public int Height
	{
		get
		{
			lock (this.sizeLock)
			{
				return this.height;
			}
		}
	}

	public int FramesWritten => Volatile.Read(ref this.framesWritten);
	public int DroppedFrames => Volatile.Read(ref this.droppedFrames);
	public bool HasFailed => Volatile.Read(ref this.failed) != 0;
	public string? Error => Volatile.Read(ref this.error);

	public RecordingSession(
		string outputPath,
		int fps,
		int maxQueuedFrames,
		IVideoFrameWriterFactory writerFactory,
		IDebugApiLogger logger)
	{
		this.OutputPath = outputPath;
		this.fps = fps;
		this.queue = new BlockingCollection<CapturedFrame>(maxQueuedFrames);
		this.Stopwatch = Stopwatch.StartNew();
		this.workerThread = new Thread(() => this.runWorker(writerFactory, logger))
		{
			IsBackground = true,
			Name = "ExR-DebugApi-Recorder",
		};
		this.workerThread.Start();
	}

	public bool TryEnqueue(byte[] rentedBuffer, int byteLength, int frameWidth, int frameHeight)
	{
		if (this.HasFailed || this.queue.IsAddingCompleted)
		{
			ArrayPool<byte>.Shared.Return(rentedBuffer);
			return false;
		}

		try
		{
			if (!this.queue.TryAdd(new CapturedFrame(rentedBuffer, byteLength, frameWidth, frameHeight)))
			{
				ArrayPool<byte>.Shared.Return(rentedBuffer);
				Interlocked.Increment(ref this.droppedFrames);
				return false;
			}
		}
		catch (ObjectDisposedException)
		{
			ArrayPool<byte>.Shared.Return(rentedBuffer);
			return false;
		}
		catch (InvalidOperationException)
		{
			ArrayPool<byte>.Shared.Return(rentedBuffer);
			return false;
		}

		lock (this.sizeLock)
		{
			if (this.width == 0 && this.height == 0)
			{
				this.width = frameWidth;
				this.height = frameHeight;
			}
		}

		return true;
	}

	public void CompleteAndWait()
	{
		try
		{
			this.queue.CompleteAdding();
		}
		catch (ObjectDisposedException)
		{
		}

		bool joined = this.workerThread.Join(TimeSpan.FromSeconds(15));
		this.Stopwatch.Stop();
		if (joined)
		{
			this.returnRemainingBuffers();
			this.queue.Dispose();
		}
	}

	private void returnRemainingBuffers()
	{
		try
		{
			while (this.queue.TryTake(out CapturedFrame remaining))
			{
				ArrayPool<byte>.Shared.Return(remaining.Buffer);
			}
		}
		catch (ObjectDisposedException)
		{
		}
	}

	private void runWorker(
		IVideoFrameWriterFactory writerFactory,
		IDebugApiLogger logger)
	{
		IVideoFrameWriter? writer = null;
		int expectedWidth = 0;
		int expectedHeight = 0;
		int expectedByteLength = 0;

		try
		{
			foreach (CapturedFrame frame in this.queue.GetConsumingEnumerable())
			{
				try
				{
					if (writer is null)
					{
						int candidateByteLength = frame.Width * frame.Height * 4;
						if (frame.ByteLength != candidateByteLength)
						{
							Interlocked.Increment(ref this.droppedFrames);
							continue;
						}

						expectedWidth = frame.Width;
						expectedHeight = frame.Height;
						expectedByteLength = candidateByteLength;
						writer = writerFactory.Create(this.OutputPath, expectedWidth, expectedHeight, this.fps);
					}
					else if (frame.Width != expectedWidth
						|| frame.Height != expectedHeight
						|| frame.ByteLength != expectedByteLength)
					{
						Interlocked.Increment(ref this.droppedFrames);
						continue;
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
			try
			{
				this.queue.CompleteAdding();
			}
			catch (ObjectDisposedException)
			{
			}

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
