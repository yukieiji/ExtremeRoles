using System;
using System.IO;

using Moq;
using Xunit;

using ExtremeRoles.DebugApi.Recording;

namespace ExtremeRoles.DebugApi.UnitTest.Recording;

public sealed class RecordPathResolverTests
{
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Resolve_WhenDirectoryIsNullOrWhitespace_ReturnsError(string? directoryPath)
	{
		// Arrange
		var envMock = new Mock<IRecordPathEnvironment>();
		var resolver = new RecordPathResolver(envMock.Object);

		// Act
		RecordPathResolution result = resolver.Resolve(directoryPath);
		bool hasError = !string.IsNullOrWhiteSpace(result.Error);

		// Assert
		Assert.False(result.Ok);
		Assert.Equal(string.Empty, result.Path);
		Assert.True(hasError);
	}

	[Fact]
	public void Resolve_WhenNoCollision_ReturnsTimestampAndPortMp4Path()
	{
		// Arrange
		var envMock = new Mock<IRecordPathEnvironment>();
		envMock.SetupGet(x => x.Now).Returns(new DateTime(2026, 12, 26, 15, 30, 45));
		envMock.SetupGet(x => x.Port).Returns(57700);
		envMock.Setup(x => x.FileExists(It.IsAny<string>())).Returns(false);
		var resolver = new RecordPathResolver(envMock.Object);
		string expected = Path.Combine(@"F:\video\AmongUS_E2E", "20261226_153045_57700.mp4");

		// Act
		RecordPathResolution result = resolver.Resolve(@"  F:\video\AmongUS_E2E  ");

		// Assert
		Assert.True(result.Ok);
		Assert.Equal(expected, result.Path);
		Assert.Equal(string.Empty, result.Error);
	}

	[Fact]
	public void Resolve_WhenInitialFileExists_AppendsSequentialSuffix()
	{
		// Arrange
		string dir = @"F:\video\AmongUS_E2E";
		string initialPath = Path.Combine(dir, "20261226_153045_57701.mp4");
		string firstSuffixPath = Path.Combine(dir, "20261226_153045_57701_001.mp4");
		string secondSuffixPath = Path.Combine(dir, "20261226_153045_57701_002.mp4");

		var envMock = new Mock<IRecordPathEnvironment>();
		envMock.SetupGet(x => x.Now).Returns(new DateTime(2026, 12, 26, 15, 30, 45));
		envMock.SetupGet(x => x.Port).Returns(57701);
		envMock.Setup(x => x.FileExists(initialPath)).Returns(true);
		envMock.Setup(x => x.FileExists(firstSuffixPath)).Returns(true);
		envMock.Setup(x => x.FileExists(secondSuffixPath)).Returns(false);

		var resolver = new RecordPathResolver(envMock.Object);

		// Act
		RecordPathResolution result = resolver.Resolve(dir);

		// Assert
		Assert.True(result.Ok);
		Assert.Equal(secondSuffixPath, result.Path);
	}

	[Fact]
	public void Resolve_WhenAllSuffixesCollide_ReturnsError()
	{
		// Arrange
		var envMock = new Mock<IRecordPathEnvironment>();
		envMock.SetupGet(x => x.Now).Returns(new DateTime(2026, 12, 26, 15, 30, 45));
		envMock.SetupGet(x => x.Port).Returns(57700);
		envMock.Setup(x => x.FileExists(It.IsAny<string>())).Returns(true);
		var resolver = new RecordPathResolver(envMock.Object);

		// Act
		RecordPathResolution result = resolver.Resolve(@"F:\video\AmongUS_E2E");
		bool hasError = !string.IsNullOrWhiteSpace(result.Error);

		// Assert
		Assert.False(result.Ok);
		Assert.Equal(string.Empty, result.Path);
		Assert.True(hasError);
	}
}
