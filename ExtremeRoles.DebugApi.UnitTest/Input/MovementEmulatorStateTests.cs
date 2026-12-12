using ExtremeRoles.DebugApi.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class MovementEmulatorStateTests
{
	[Fact]
	public void StartDirection_WithDuration_StopsWhenExpired()
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.StartDirection(3.0f, 4.0f, 0.5f);

		// Act - Step 1
		bool active1 = emulator.TryStep(0.0f, 0.0f, 0.2f, out float x1, out float y1);
		bool rightPressed = emulator.IsMovementActionPressed(MovementEmulatorState.RewiredRightActionId);
		bool upPressed = emulator.IsMovementActionPressed(MovementEmulatorState.RewiredUpActionId);

		// Assert - Step 1
		Assert.True(active1);
		Assert.Equal(0.6f, x1, 3);
		Assert.Equal(0.8f, y1, 3);
		Assert.True(rightPressed);
		Assert.True(upPressed);

		// Act - Step 2 (Expire)
		bool active2 = emulator.TryStep(0.0f, 0.0f, 0.4f, out float x2, out float y2);

		// Assert - Step 2
		Assert.False(active2);
		Assert.Equal(0.0f, x2, 3);
		Assert.Equal(0.0f, y2, 3);
		Assert.False(emulator.IsActive);
	}

	[Fact]
	public void StartWalkTo_StopsWhenWithinStopDistance()
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.StartWalkTo(10.0f, 0.0f, 0.5f, 5.0f);

		// Act - Far from target
		bool moving = emulator.TryStep(2.0f, 0.0f, 0.1f, out float dx, out float dy);

		// Assert
		Assert.True(moving);
		Assert.Equal(1.0f, dx, 3);
		Assert.Equal(0.0f, dy, 3);

		// Act - Arrived
		bool arrived = emulator.TryStep(9.7f, 0.0f, 0.1f, out float ax, out float ay);

		// Assert
		Assert.False(arrived);
		Assert.Equal(0.0f, ax, 3);
		Assert.Equal(0.0f, ay, 3);
		Assert.False(emulator.IsActive);
	}
}
