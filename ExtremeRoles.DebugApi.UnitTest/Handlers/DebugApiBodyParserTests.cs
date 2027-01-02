using ExtremeRoles.DebugApi.Handlers;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Handlers;

public sealed class DebugApiBodyParserTests
{
	private enum SampleEnum
	{
		First = 1,
		Second = 2,
	}

	private sealed record SampleDto(byte PlayerId, string? Name);
	private sealed record SampleEnumDto(SampleEnum? Kind);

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

	[Theory]
	[InlineData("{\"kind\": \"Second\"}", "Second")]
	[InlineData("{\"kind\": 2}", "Second")]
	public void TryDeserializeJson_EnumStringOrInteger_ReturnsExpectedValue(string json, string expectedName)
	{
		// Arrange
		string input = json;

		// Act
		bool ok = DebugApiBodyParser.TryDeserializeJson(input, out SampleEnumDto? dto, out string error);
		string actualName = dto?.Kind?.ToString() ?? string.Empty;

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.NotNull(dto);
		Assert.Equal(expectedName, actualName);
	}
}
