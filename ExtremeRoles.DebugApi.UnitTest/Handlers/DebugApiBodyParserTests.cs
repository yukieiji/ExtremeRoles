using ExtremeRoles.DebugApi.Handlers;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Handlers;

public sealed class DebugApiBodyParserTests
{
	private sealed record SampleDto(byte PlayerId, string? Name);

	[Fact]
	public void TryDeserializeJson_ValidJson_ReturnsTrueWithDto()
	{
		// Arrange
		string json = "{\"playerId\": 3, \"name\": \"Alice\"}";

		// Act
		bool ok = DebugApiBodyParser.TryDeserializeJson(json, out SampleDto? dto, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.NotNull(dto);
		Assert.Equal((byte)3, dto.PlayerId);
		Assert.Equal("Alice", dto.Name);
	}

	[Fact]
	public void TryDeserializeJson_EmptyJson_ReturnsTrueWithNullDto()
	{
		// Arrange
		string json = "   ";

		// Act
		bool ok = DebugApiBodyParser.TryDeserializeJson(json, out SampleDto? dto, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.Null(dto);
	}

	[Fact]
	public void TryDeserializeJson_NullLiteral_ReturnsTrueWithNullDto()
	{
		// Arrange
		string json = "null";

		// Act
		bool ok = DebugApiBodyParser.TryDeserializeJson(json, out SampleDto? dto, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.Null(dto);
	}

	[Theory]
	[InlineData("{invalid")]
	[InlineData("{\"playerId\": 999}")]
	public void TryDeserializeJson_MalformedOrOverflowJson_ReturnsFalseWithError(string json)
	{
		// Arrange
		string input = json;

		// Act
		bool ok = DebugApiBodyParser.TryDeserializeJson(input, out SampleDto? dto, out string error);

		// Assert
		Assert.False(ok);
		Assert.Null(dto);
		Assert.NotEmpty(error);
	}
}
