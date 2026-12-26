using System;
using System.Collections.Generic;

using Xunit;

using ExtremeRoles.DebugApi.Recording;

namespace ExtremeRoles.DebugApi.UnitTest.Recording;

public sealed class FfmpegArgumentBuilderTests
{
	[Fact]
	public void Build_WithValidParameters_ReturnsExpectedArguments()
	{
		// Arrange
		string outputPath = @"F:\video\AmongUS_E2E\20261226_153045_57700.mp4";

		// Act
		IReadOnlyList<string> args = FfmpegArgumentBuilder.Build(1280, 720, 20, outputPath);

		// Assert
		Assert.Equal(
			[
				"-y",
				"-f", "rawvideo",
				"-pixel_format", "rgba",
				"-video_size", "1280x720",
				"-framerate", "20",
				"-i", "pipe:0",
				"-vf", "vflip,pad=ceil(iw/2)*2:ceil(ih/2)*2",
				"-c:v", "libx264",
				"-preset", "ultrafast",
				"-pix_fmt", "yuv420p",
				"-movflags", "+faststart",
				outputPath,
			],
			args);
	}

	[Theory]
	[InlineData(0, 720, 20)]
	[InlineData(-1, 720, 20)]
	[InlineData(1280, 0, 20)]
	[InlineData(1280, -1, 20)]
	[InlineData(1280, 720, 0)]
	[InlineData(1280, 720, -5)]
	public void Build_WithNonPositiveNumericParameters_ThrowsArgumentOutOfRangeException(
		int width,
		int height,
		int fps)
	{
		// Arrange
		Exception? caught = null;

		// Act
		try
		{
			FfmpegArgumentBuilder.Build(width, height, fps, "out.mp4");
		}
		catch (Exception ex)
		{
			caught = ex;
		}

		// Assert
		Assert.IsType<ArgumentOutOfRangeException>(caught);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Build_WithEmptyOrNullOutputPath_ThrowsArgumentException(string? outputPath)
	{
		// Arrange
		Exception? caught = null;

		// Act
		try
		{
			FfmpegArgumentBuilder.Build(1280, 720, 20, outputPath!);
		}
		catch (Exception ex)
		{
			caught = ex;
		}

		// Assert
		Assert.IsType<ArgumentException>(caught);
	}
}
