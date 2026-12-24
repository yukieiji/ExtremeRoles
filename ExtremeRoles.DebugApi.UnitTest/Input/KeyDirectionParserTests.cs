using ExtremeRoles.DebugApi.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class KeyDirectionParserTests
{
	[Theory]
	[InlineData("W", 0.0f, 1.0f)]
	[InlineData("Up", 0.0f, 1.0f)]
	[InlineData("UpArrow", 0.0f, 1.0f)]
	[InlineData("S", 0.0f, -1.0f)]
	[InlineData("Down", 0.0f, -1.0f)]
	[InlineData("DownArrow", 0.0f, -1.0f)]
	[InlineData("A", -1.0f, 0.0f)]
	[InlineData("Left", -1.0f, 0.0f)]
	[InlineData("LeftArrow", -1.0f, 0.0f)]
	[InlineData("D", 1.0f, 0.0f)]
	[InlineData("Right", 1.0f, 0.0f)]
	[InlineData("RightArrow", 1.0f, 0.0f)]
	[InlineData("  w ", 0.0f, 1.0f)]
	public void TryParse_SupportedSingleKey_ReturnsUnitVector(string key, float expectedX, float expectedY)
	{
		// Arrange
		string[] keys = [key];

		// Act
		bool ok = KeyDirectionParser.TryParse(keys, out float x, out float y, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(expectedX, x, 3);
		Assert.Equal(expectedY, y, 3);
		Assert.Equal(string.Empty, error);
	}

	[Fact]
	public void TryParse_DiagonalKeys_ReturnsNormalizedVector()
	{
		// Arrange
		string[] keys = ["Up", "Right"];

		// Act
		bool ok = KeyDirectionParser.TryParse(keys, out float x, out float y, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(0.7071f, x, 3);
		Assert.Equal(0.7071f, y, 3);
		Assert.Equal(string.Empty, error);
	}

	[Fact]
	public void TryParse_OppositeKeys_CancelsToZero()
	{
		// Arrange
		string[] keys = ["A", "D"];

		// Act
		bool ok = KeyDirectionParser.TryParse(keys, out float x, out float y, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(0.0f, x, 3);
		Assert.Equal(0.0f, y, 3);
		Assert.Equal(string.Empty, error);
	}

	[Fact]
	public void TryParse_EmptyKeys_ReturnsFalse()
	{
		// Arrange
		string[] keys = [];

		// Act
		bool ok = KeyDirectionParser.TryParse(keys, out float _, out float _, out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryParse_BlankKeyElement_ReturnsFalse()
	{
		// Arrange
		string[] keys = [" "];

		// Act
		bool ok = KeyDirectionParser.TryParse(keys, out float _, out float _, out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryParse_UnknownKey_ReturnsFalse()
	{
		// Arrange
		string[] keys = ["W", "Space"];

		// Act
		bool ok = KeyDirectionParser.TryParse(keys, out float _, out float _, out string error);

		// Assert
		Assert.False(ok);
		Assert.Contains("Space", error);
	}
}
