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
		var settings = new DebugApiSettings(configValue, true);

		// Act
		bool result = settings.ShouldAutoHostOnStartup(envValue);

		// Assert
		Assert.Equal(expected, result);
	}
}
