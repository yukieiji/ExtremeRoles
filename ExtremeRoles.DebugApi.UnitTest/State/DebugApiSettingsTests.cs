using ExtremeRoles.DebugApi.State;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.State;

public sealed class DebugApiSettingsTests
{
	[Theory]
	[InlineData(true, null, true)]
	[InlineData(false, "1", true)]
	[InlineData(false, "0", false)]
	[InlineData(false, null, false)]
	public void ShouldAutoHostOnStartup_ReturnsExpectedValue(
		bool configValue,
		string? envValue,
		bool expected)
	{
		// Arrange
		var settings = new DebugApiSettings(configValue, true, string.Empty, string.Empty);

		// Act
		bool result = settings.ShouldAutoHostOnStartup(envValue);

		// Assert
		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(@"F:\video\AmongUS_E2E", "1", true)]
	[InlineData(@"F:\video\AmongUS_E2E", "0", false)]
	[InlineData(@"F:\video\AmongUS_E2E", null, false)]
	[InlineData("", "1", false)]
	[InlineData("   ", "1", false)]
	public void ShouldAutoRecordOnStartup_ReturnsExpectedValue(
		string recordPath,
		string? envValue,
		bool expected)
	{
		// Arrange
		var settings = new DebugApiSettings(false, true, recordPath, string.Empty);

		// Act
		bool result = settings.ShouldAutoRecordOnStartup(envValue);

		// Assert
		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData("", "ffmpeg")]
	[InlineData("   ", "ffmpeg")]
	[InlineData(@"  C:\tools\ffmpeg.exe  ", @"C:\tools\ffmpeg.exe")]
	public void FfmpegPath_NormalizesOrFallsBackToDefault(
		string configuredFfmpegPath,
		string expected)
	{
		// Arrange & Act
		var settings = new DebugApiSettings(false, true, @"  F:\video\AmongUS_E2E  ", configuredFfmpegPath);

		// Assert
		Assert.Equal(expected, settings.FfmpegPath);
		Assert.Equal(@"F:\video\AmongUS_E2E", settings.RecordPath);
	}
}
