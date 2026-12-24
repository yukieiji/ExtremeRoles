using ExtremeRoles.DebugApi.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class MovementEmulatorStateTests
{
	[Fact]
	public void TryStartDirection_ValidInput_NormalizesAndActivates()
	{
		// Arrange
		var emulator = new MovementEmulatorState();

		// Act
		bool started = emulator.TryStartDirection(3.0f, 4.0f, 0.5f, out string error);
		MovementSnapshot snapshot = emulator.GetSnapshot();

		// Assert
		Assert.True(started);
		Assert.Equal(string.Empty, error);
		Assert.Equal(MovementMode.Direction, snapshot.Mode);
		Assert.Equal(0.6f, snapshot.DirectionX, 3);
		Assert.Equal(0.8f, snapshot.DirectionY, 3);
		Assert.Equal(0.5f, snapshot.RemainingSeconds);
	}

	[Fact]
	public void TryStartDirection_ZeroVector_SetsZeroDirection()
	{
		// Arrange
		var emulator = new MovementEmulatorState();

		// Act
		bool started = emulator.TryStartDirection(0.0f, 0.0f, null, out string error);
		MovementSnapshot snapshot = emulator.GetSnapshot();

		// Assert
		Assert.True(started);
		Assert.Equal(string.Empty, error);
		Assert.Equal(0.0f, snapshot.DirectionX, 3);
		Assert.Equal(0.0f, snapshot.DirectionY, 3);
	}

	[Theory]
	[InlineData(float.NaN, 0.0f, null)]
	[InlineData(0.0f, float.PositiveInfinity, null)]
	[InlineData(1.0f, 0.0f, 0.0f)]
	[InlineData(1.0f, 0.0f, -1.0f)]
	[InlineData(1.0f, 0.0f, float.NaN)]
	public void TryStartDirection_InvalidValues_ReturnsFalse(float x, float y, float? duration)
	{
		// Arrange
		var emulator = new MovementEmulatorState();

		// Act
		bool started = emulator.TryStartDirection(x, y, duration, out string error);
		bool active = emulator.IsActive;

		// Assert
		Assert.False(started);
		Assert.NotEmpty(error);
		Assert.False(active);
	}

	[Theory]
	[InlineData(float.NaN, 0.0f, 0.2f, null)]
	[InlineData(0.0f, float.NegativeInfinity, 0.2f, null)]
	[InlineData(1.0f, 2.0f, 0.0f, null)]
	[InlineData(1.0f, 2.0f, float.NaN, null)]
	[InlineData(1.0f, 2.0f, 0.2f, 0.0f)]
	[InlineData(1.0f, 2.0f, 0.2f, float.PositiveInfinity)]
	public void TryStartWalkTo_InvalidValues_ReturnsFalse(float x, float y, float stopDist, float? timeout)
	{
		// Arrange
		var emulator = new MovementEmulatorState();

		// Act
		bool started = emulator.TryStartWalkTo(x, y, stopDist, timeout, out string error);
		bool active = emulator.IsActive;

		// Assert
		Assert.False(started);
		Assert.NotEmpty(error);
		Assert.False(active);
	}

	[Fact]
	public void TryStep_WhenIdle_ReturnsFalse()
	{
		// Arrange
		var emulator = new MovementEmulatorState();

		// Act
		bool active = emulator.TryStep(0.0f, 0.0f, 0.1f, out float outX, out float outY);

		// Assert
		Assert.False(active);
		Assert.Equal(0.0f, outX, 3);
		Assert.Equal(0.0f, outY, 3);
	}

	[Fact]
	public void TryStep_WithNonFiniteInput_ReturnsFalse()
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.TryStartDirection(1.0f, 0.0f, 1.0f, out string _);

		// Act
		bool active = emulator.TryStep(float.NaN, 0.0f, 0.1f, out float outX, out float outY);

		// Assert
		Assert.False(active);
		Assert.Equal(0.0f, outX, 3);
		Assert.Equal(0.0f, outY, 3);
	}

	[Fact]
	public void TryStep_DirectionBeforeExpiry_ReturnsDirectionVector()
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.TryStartDirection(3.0f, 4.0f, 0.5f, out string _);

		// Act
		bool active = emulator.TryStep(0.0f, 0.0f, 0.2f, out float x, out float y);

		// Assert
		Assert.True(active);
		Assert.Equal(0.6f, x, 3);
		Assert.Equal(0.8f, y, 3);
	}

	[Fact]
	public void TryStep_DirectionWhenExpired_StopsAndReturnsFalse()
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.TryStartDirection(3.0f, 4.0f, 0.5f, out string _);

		// Act
		bool active = emulator.TryStep(0.0f, 0.0f, 0.6f, out float x, out float y);
		bool isActive = emulator.IsActive;

		// Assert
		Assert.False(active);
		Assert.Equal(0.0f, x, 3);
		Assert.Equal(0.0f, y, 3);
		Assert.False(isActive);
	}

	[Fact]
	public void TryStep_WalkToFarFromTarget_ReturnsUnitDirectionToTarget()
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.TryStartWalkTo(10.0f, 0.0f, 0.5f, 5.0f, out string _);

		// Act
		bool moving = emulator.TryStep(2.0f, 0.0f, 0.1f, out float dx, out float dy);

		// Assert
		Assert.True(moving);
		Assert.Equal(1.0f, dx, 3);
		Assert.Equal(0.0f, dy, 3);
	}

	[Fact]
	public void TryStep_WalkToWithinStopDistance_StopsAndReturnsFalse()
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.TryStartWalkTo(10.0f, 0.0f, 0.5f, 5.0f, out string _);

		// Act
		bool arrived = emulator.TryStep(9.7f, 0.0f, 0.1f, out float ax, out float ay);
		bool isActive = emulator.IsActive;

		// Assert
		Assert.False(arrived);
		Assert.Equal(0.0f, ax, 3);
		Assert.Equal(0.0f, ay, 3);
		Assert.False(isActive);
	}

	[Fact]
	public void Stop_WhenActive_ResetsToIdle()
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.TryStartDirection(1.0f, 0.0f, 2.0f, out string _);

		// Act
		emulator.Stop();
		bool isActive = emulator.IsActive;
		MovementSnapshot snapshot = emulator.GetSnapshot();

		// Assert
		Assert.False(isActive);
		Assert.Equal(MovementMode.Idle, snapshot.Mode);
	}

	[Theory]
	[InlineData(1.0f, 0.0f, MovementEmulatorState.RewiredRightActionId, true)]
	[InlineData(-1.0f, 0.0f, MovementEmulatorState.RewiredLeftActionId, true)]
	[InlineData(0.0f, 1.0f, MovementEmulatorState.RewiredUpActionId, true)]
	[InlineData(0.0f, -1.0f, MovementEmulatorState.RewiredDownActionId, true)]
	[InlineData(1.0f, 0.0f, 999, false)]
	public void IsMovementActionPressed_ReturnsExpectedState(
		float dirX,
		float dirY,
		int actionId,
		bool expected)
	{
		// Arrange
		var emulator = new MovementEmulatorState();
		emulator.TryStartDirection(dirX, dirY, 1.0f, out string _);

		// Act
		bool pressed = emulator.IsMovementActionPressed(actionId);

		// Assert
		Assert.Equal(expected, pressed);
	}

	[Fact]
	public void IsMovementActionPressed_WhenIdle_ReturnsFalse()
	{
		// Arrange
		var emulator = new MovementEmulatorState();

		// Act
		bool pressed = emulator.IsMovementActionPressed(MovementEmulatorState.RewiredRightActionId);

		// Assert
		Assert.False(pressed);
	}
}
