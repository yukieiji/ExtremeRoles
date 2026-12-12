using ExtremeRoles.DebugApi.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class KeyDirectionParserTests
{
	[Fact]
	public void TryParse_SingleKey_ReturnsUnitVector()
	{
		// Arrange
		string[] keys = ["W"];

		// Act
		bool ok = KeyDirectionParser.TryParse(keys, out float x, out float y, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(0.0f, x, 3);
		Assert.Equal(1.0f, y, 3);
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
