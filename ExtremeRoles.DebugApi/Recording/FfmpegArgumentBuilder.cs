using System;
using System.Collections.Generic;
using System.Globalization;

namespace ExtremeRoles.DebugApi.Recording;

#nullable enable

internal static class FfmpegArgumentBuilder
{
	public static IReadOnlyList<string> Build(int width, int height, int fps, string outputPath)
	{
		if (width <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(width), "Width must be positive.");
		}

		if (height <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(height), "Height must be positive.");
		}

		if (fps <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(fps), "FPS must be positive.");
		}

		if (string.IsNullOrWhiteSpace(outputPath))
		{
			throw new ArgumentException("Output path must not be empty.", nameof(outputPath));
		}

		string size = $"{width.ToString(CultureInfo.InvariantCulture)}x{height.ToString(CultureInfo.InvariantCulture)}";
		string framerate = fps.ToString(CultureInfo.InvariantCulture);

		return
		[
			"-y",
			"-f", "rawvideo",
			"-pixel_format", "rgba",
			"-video_size", size,
			"-framerate", framerate,
			"-i", "pipe:0",
			"-vf", "vflip,pad=ceil(iw/2)*2:ceil(ih/2)*2",
			"-c:v", "libx264",
			"-preset", "ultrafast",
			"-pix_fmt", "yuv420p",
			"-movflags", "+faststart",
			outputPath,
		];
	}
}
