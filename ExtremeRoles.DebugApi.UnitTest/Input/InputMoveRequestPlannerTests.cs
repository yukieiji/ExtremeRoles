using ExtremeRoles.DebugApi.Input;
using Moq;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class InputMoveRequestPlannerTests
{
	[Fact]
	public void TryExecute_WalkToWithTargets_StartsWalkTo()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		string outErr = string.Empty;
		movement.Setup(x => x.TryStartWalkTo(1.0f, 2.0f, 0.2f, 5.0f, out outErr)).Returns(true);
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute(null, null, null, null, 1.0f, 2.0f, null, null, 5.0f, out string message, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.Contains("walk_to", message);
	}

	[Fact]
	public void TryExecute_WalkToMissingTargets_ReturnsFalse()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute("walk_to", null, null, null, 1.0f, null, null, null, null, out string _, out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryExecute_WalkToWhenStartFails_ReturnsFalse()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		string outErr = "Invalid target";
		movement.Setup(x => x.TryStartWalkTo(1.0f, 2.0f, 0.2f, null, out outErr)).Returns(false);
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute("walk_to", null, null, null, 1.0f, 2.0f, null, null, null, out string _, out string error);

		// Assert
		Assert.False(ok);
		Assert.Equal("Invalid target", error);
	}

	[Fact]
	public void TryExecute_UnknownMode_ReturnsFalse()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute("fly", null, 1.0f, 0.0f, null, null, null, null, null, out string _, out string error);

		// Assert
		Assert.False(ok);
		Assert.Contains("fly", error);
	}

	[Fact]
	public void TryExecute_DirectionWithKeys_StartsDirection()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		string outErr = string.Empty;
		movement.Setup(x => x.TryStartDirection(0.0f, 1.0f, 1.0f, out outErr)).Returns(true);
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute("direction", ["W"], null, null, null, null, null, 1.0f, null, out string message, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.Contains("direction", message);
	}

	[Fact]
	public void TryExecute_DirectionWithInvalidKeys_ReturnsFalse()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute("direction", ["Space"], null, null, null, null, null, null, null, out string _, out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryExecute_DirectionWithXY_StartsDirection()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		string outErr = string.Empty;
		movement.Setup(x => x.TryStartDirection(1.0f, 0.0f, null, out outErr)).Returns(true);
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute(null, null, 1.0f, null, null, null, null, null, null, out string message, out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		Assert.Contains("direction", message);
	}

	[Fact]
	public void TryExecute_DirectionWhenStartFails_ReturnsFalse()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		string outErr = "Invalid direction";
		movement.Setup(x => x.TryStartDirection(1.0f, 0.0f, null, out outErr)).Returns(false);
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute("direction", null, 1.0f, 0.0f, null, null, null, null, null, out string _, out string error);

		// Assert
		Assert.False(ok);
		Assert.Equal("Invalid direction", error);
	}

	[Fact]
	public void TryExecute_NoDirectionInputs_ReturnsFalse()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		var planner = new InputMoveRequestPlanner(movement.Object);

		// Act
		bool ok = planner.TryExecute("direction", null, null, null, null, null, null, null, null, out string _, out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}
}
