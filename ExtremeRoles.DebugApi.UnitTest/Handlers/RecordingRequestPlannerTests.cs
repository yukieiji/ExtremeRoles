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

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(expectedCommandName, plan.Command.ToString());
	}

	[Fact]
	public void Plan_WhenEnabledAndActionAgree_ReturnsCommand()
	{
		// Arrange
		var request = new RecordingToggleRequestDto(true, "start", null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(RecordingCommand.Start, plan.Command);
	}

	[Fact]
	public void Plan_WhenEnabledAndActionConflict_ReturnsError()
	{
		// Arrange
		var request = new RecordingToggleRequestDto(true, "stop", null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);

		// Assert
		Assert.False(plan.Ok);
		Assert.False(string.IsNullOrWhiteSpace(plan.Error));
	}

	[Fact]
	public void Plan_WhenActionIsInvalid_ReturnsError()
	{
		// Arrange
		var request = new RecordingToggleRequestDto(null, "pause", null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);

		// Assert
		Assert.False(plan.Ok);
		Assert.False(string.IsNullOrWhiteSpace(plan.Error));
	}

	[Fact]
	public void Plan_WhenBothEnabledAndActionAreOmitted_ReturnsToggle()
	{
		// Arrange
		var request = new RecordingToggleRequestDto(null, null, null);

		// Act
		RecordingRequestPlan plan = RecordingRequestPlanner.Plan(request);

		// Assert
		Assert.True(plan.Ok);
		Assert.Equal(RecordingCommand.Toggle, plan.Command);
	}
}
