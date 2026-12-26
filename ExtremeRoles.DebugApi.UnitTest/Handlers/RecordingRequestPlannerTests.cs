using Xunit;

using ExtremeRoles.DebugApi.Handlers;
using ExtremeRoles.DebugApi.Recording;

namespace ExtremeRoles.DebugApi.UnitTest.Handlers;

public sealed class RecordingRequestPlannerTests
{
	[Fact]
	public void Plan_WhenRequestIsNull_ReturnsToggle()
	{
		// Arrange
		RecordingToggleRequestDto? request = null;

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(RecordingCommand.Toggle, plan.Command);
		Assert.Null(plan.DirectoryOverride);
	}

	[Fact]
	public void Plan_WhenEnabledIsTrue_ReturnsStartWithTrimmedPath()
	{
		// Arrange
		var request = new RecordingToggleRequestDto(true, null, @"  F:\video\AmongUS_E2E  ");

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(RecordingCommand.Start, plan.Command);
		Assert.Equal(@"F:\video\AmongUS_E2E", plan.DirectoryOverride);
	}

	[Fact]
	public void Plan_WhenEnabledIsFalse_ReturnsStop()
	{
		// Arrange
		var request = new RecordingToggleRequestDto(false, null, "   ");

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(RecordingCommand.Stop, plan.Command);
		Assert.Null(plan.DirectoryOverride);
	}

	[Theory]
	[InlineData("start", "Start")]
	[InlineData("STOP", "Stop")]
	[InlineData("  Toggle  ", "Toggle")]
	public void Plan_WhenActionIsValid_ReturnsMatchingCommand(string action, string expectedCommandName)
	{
		// Arrange
		var request = new RecordingToggleRequestDto(null, action, null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);
		string actualCommandName = plan.Command.ToString();

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(expectedCommandName, actualCommandName);
	}

	[Theory]
	[InlineData(true, "start", "Start")]
	[InlineData(false, "stop", "Stop")]
	public void Plan_WhenEnabledAndActionAgree_ReturnsCommand(
		bool enabled,
		string action,
		string expectedCommandName)
	{
		// Arrange
		var request = new RecordingToggleRequestDto(enabled, action, null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);
		string actualCommandName = plan.Command.ToString();

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(expectedCommandName, actualCommandName);
	}

	[Theory]
	[InlineData(true, "stop")]
	[InlineData(false, "start")]
	[InlineData(true, "toggle")]
	public void Plan_WhenEnabledAndActionConflict_ReturnsError(bool enabled, string action)
	{
		// Arrange
		var request = new RecordingToggleRequestDto(enabled, action, null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);
		bool hasError = !string.IsNullOrWhiteSpace(plan.Error);

		// Assert
		Assert.False(plan.Ok);
		Assert.True(hasError);
	}

	[Fact]
	public void Plan_WhenActionIsInvalid_ReturnsError()
	{
		// Arrange
		var request = new RecordingToggleRequestDto(null, "pause", null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);
		bool hasError = !string.IsNullOrWhiteSpace(plan.Error);

		// Assert
		Assert.False(plan.Ok);
		Assert.True(hasError);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("   ")]
	public void Plan_WhenBothEnabledAndActionAreOmittedOrWhitespace_ReturnsToggle(string? action)
	{
		// Arrange
		var request = new RecordingToggleRequestDto(null, action, null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(RecordingCommand.Toggle, plan.Command);
	}
}
