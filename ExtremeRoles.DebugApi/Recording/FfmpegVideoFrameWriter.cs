using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal sealed class FfmpegVideoFrameWriterFactory(
	IDebugApiSettings settings,
	IDebugApiLogger logger) : IVideoFrameWriterFactory
{
	private readonly IDebugApiSettings settings = settings;
	private readonly IDebugApiLogger logger = logger;

	public IVideoFrameWriter Create(string outputPath, int width, int height, int fps)
	{
		string? directory = Path.GetDirectoryName(outputPath);
		if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
		{
			Directory.CreateDirectory(directory);
		}

		return new FfmpegVideoFrameWriter(
			this.settings.FfmpegPath,
			outputPath,
			width,
			height,
			fps,
			this.logger);
	}
}

internal sealed class FfmpegVideoFrameWriter : IVideoFrameWriter
{
	private const int maxErrorLines = 20;
	private const int finalizeTimeoutMs = 10000;

	private readonly Process process;
	private readonly Stream stdinStream;
	private readonly IDebugApiLogger logger;
	private readonly object stderrLock = new();
	private readonly Queue<string> stderrLines = new();
	private bool finalized;
	private bool disposed;

	public FfmpegVideoFrameWriter(
		string ffmpegPath,
		string outputPath,
		int width,
		int height,
		int fps,
		IDebugApiLogger logger)
	{
		this.logger = logger;

		var startInfo = new ProcessStartInfo
		{
			FileName = ffmpegPath,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardInput = true,
			RedirectStandardError = true,
			RedirectStandardOutput = false,
		};

		IReadOnlyList<string> args = FfmpegArgumentBuilder.Build(width, height, fps, outputPath);
		foreach (string arg in args)
		{
			startInfo.ArgumentList.Add(arg);
		}

		var proc = new Process
		{
			StartInfo = startInfo,
		};
		proc.ErrorDataReceived += this.onErrorDataReceived;

		if (!proc.Start())
		{
			proc.Dispose();
			throw new InvalidOperationException($"Failed to start ffmpeg process: '{ffmpegPath}'.");
		}

		try
		{
			proc.BeginErrorReadLine();
			this.process = proc;
			this.stdinStream = proc.StandardInput.BaseStream;
		}
		catch
		{
			try
			{
				if (!proc.HasExited)
				{
					proc.Kill(true);
					proc.WaitForExit(3000);
				}
			}
			catch
			{
			}

			proc.ErrorDataReceived -= this.onErrorDataReceived;
			proc.Dispose();
			throw;
		}
	}

	public void WriteFrame(byte[] rgbaPixels, int length)
	{
		if (this.disposed || this.finalized)
		{
			return;
		}

		if (this.process.HasExited)
		{
			throw new InvalidOperationException(
				$"ffmpeg exited unexpectedly (code={this.process.ExitCode}): {this.getStderrSummary()}");
		}

		try
		{
			this.stdinStream.Write(rgbaPixels, 0, length);
		}
		catch (IOException ex)
		{
			throw new InvalidOperationException(
				$"ffmpeg pipe write failed: {ex.Message} ({this.getStderrSummary()})",
				ex);
		}
	}

	public void FinalizeVideo()
	{
		if (this.disposed || this.finalized)
		{
			return;
		}

		this.finalized = true;
		try
		{
			this.stdinStream.Flush();
			this.process.StandardInput.Close();
		}
		catch (IOException ex)
		{
			this.logger.LogWarning($"Failed to close ffmpeg stdin cleanly: {ex.Message}");
		}

		if (!this.process.WaitForExit(finalizeTimeoutMs))
		{
			this.logger.LogWarning("ffmpeg did not exit within timeout; killing process.");
			try
			{
				this.process.Kill(true);
				this.process.WaitForExit(3000);
			}
			catch (Exception ex)
			{
				this.logger.LogWarning($"Failed to kill ffmpeg process: {ex.Message}");
			}

			throw new TimeoutException(
				$"ffmpeg did not exit within {finalizeTimeoutMs}ms: {this.getStderrSummary()}");
		}

		if (this.process.ExitCode != 0)
		{
			throw new InvalidOperationException(
				$"ffmpeg exited with code {this.process.ExitCode}: {this.getStderrSummary()}");
		}
	}

	public void Dispose()
	{
		if (this.disposed)
		{
			return;
		}

		this.disposed = true;
		try
		{
			if (!this.finalized && !this.process.HasExited)
			{
				this.process.StandardInput.Close();
				if (!this.process.WaitForExit(3000))
				{
					this.process.Kill(true);
					this.process.WaitForExit(3000);
				}
			}
		}
		catch (Exception ex)
		{
			this.logger.LogWarning($"Error while disposing ffmpeg process: {ex.Message}");
		}
		finally
		{
			this.process.ErrorDataReceived -= this.onErrorDataReceived;
			this.process.Dispose();
		}
	}

	private void onErrorDataReceived(object sender, DataReceivedEventArgs e)
	{
		if (string.IsNullOrWhiteSpace(e.Data))
		{
			return;
		}

		lock (this.stderrLock)
		{
			if (this.stderrLines.Count >= maxErrorLines)
			{
				this.stderrLines.Dequeue();
			}

			this.stderrLines.Enqueue(e.Data);
		}
	}

	private string getStderrSummary()
	{
		lock (this.stderrLock)
		{
			if (this.stderrLines.Count == 0)
			{
				return "(no stderr)";
			}

			var sb = new StringBuilder();
			foreach (string line in this.stderrLines)
			{
				if (sb.Length > 0)
				{
					sb.Append(" | ");
				}

				sb.Append(line);
			}

			return sb.ToString();
		}
	}
}
