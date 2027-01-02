using System;

using ExtremeRoles.DebugApi.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class AbilityEventRecorderTests
{
	[Fact]
	public void EndClick_WhenLocked_RecordsLockedResult()
	{
		// Arrange
		var recorder = new AbilityEventRecorder();
		var timestamp = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
		recorder.BeginClick(1, "TestButton", "Ready", true, true);

		// Act
		recorder.EndClick(1, "Ready", 10, timestamp);
		AbilityClickEventDto? actual = recorder.GetLatestClick(1);

		// Assert
		Assert.NotNull(actual);
		Assert.Equal("Locked", actual.Value.Result);
		Assert.Equal("TestButton", actual.Value.ButtonText);
		Assert.Equal("Ready", actual.Value.PreviousState);
		Assert.Equal("Ready", actual.Value.NewState);
		Assert.Equal(10, actual.Value.FrameCount);
		Assert.Equal(timestamp, actual.Value.TimestampUtc);
	}

	[Fact]
	public void EndClick_WhenIsUseFalse_RecordsIsUseFalseResult()
	{
		// Arrange
		var recorder = new AbilityEventRecorder();
		var timestamp = new DateTimeOffset(2026, 12, 22, 12, 0, 1, TimeSpan.Zero);
		recorder.BeginClick(2, "TestButton", "Ready", false, false);

		// Act
		recorder.EndClick(2, "Ready", 11, timestamp);
		AbilityClickEventDto? actual = recorder.GetLatestClick(2);

		// Assert
		Assert.NotNull(actual);
		Assert.Equal("IsUseFalse", actual.Value.Result);
	}

	[Fact]
	public void EndClick_WhenStatusChangedDuringClick_RecordsSucceededResultAndStateChange()
	{
		// Arrange
		var recorder = new AbilityEventRecorder();
		var timestamp = new DateTimeOffset(2026, 12, 22, 12, 0, 2, TimeSpan.Zero);
		recorder.BeginClick(3, "TestButton", "Ready", false, true);
		recorder.RecordStateChange(3, "TestButton", "Ready", "Activating", 12, timestamp);

		// Act
		recorder.EndClick(3, "Activating", 12, timestamp);
		AbilityClickEventDto? click = recorder.GetLatestClick(3);
		AbilityStateChangeDto? stateChange = recorder.GetLatestStateChange(3);

		// Assert
		Assert.NotNull(click);
		Assert.Equal("Succeeded", click.Value.Result);
		Assert.Equal("Ready", click.Value.PreviousState);
		Assert.Equal("Activating", click.Value.NewState);
		Assert.NotNull(stateChange);
		Assert.Equal("Ready", stateChange.Value.PreviousState);
		Assert.Equal("Activating", stateChange.Value.NewState);
	}

	[Fact]
	public void EndClick_WhenStatusDidNotChange_RecordsTryUseAbilityFalseResult()
	{
		// Arrange
		var recorder = new AbilityEventRecorder();
		var timestamp = new DateTimeOffset(2026, 12, 22, 12, 0, 3, TimeSpan.Zero);
		recorder.BeginClick(4, "TestButton", "Ready", false, true);

		// Act
		recorder.EndClick(4, "Ready", 13, timestamp);
		AbilityClickEventDto? click = recorder.GetLatestClick(4);

		// Assert
		Assert.NotNull(click);
		Assert.Equal("TryUseAbilityFalse", click.Value.Result);
	}

	[Fact]
	public void EndClick_WithoutBeginClick_DoesNotRecordClick()
	{
		// Arrange
		var recorder = new AbilityEventRecorder();
		var timestamp = new DateTimeOffset(2026, 12, 22, 12, 0, 4, TimeSpan.Zero);

		// Act
		recorder.EndClick(5, "Ready", 14, timestamp);
		AbilityClickEventDto? click = recorder.GetLatestClick(5);

		// Assert
		Assert.Null(click);
	}

	[Fact]
	public void GetLatestStateChange_WhenUnrecorded_ReturnsNull()
	{
		// Arrange
		var recorder = new AbilityEventRecorder();

		// Act
		AbilityStateChangeDto? stateChange = recorder.GetLatestStateChange(99);

		// Assert
		Assert.Null(stateChange);
	}
}
