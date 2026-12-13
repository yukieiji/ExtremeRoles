using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using Moq;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Patches.Input;

public sealed class KeyboardJoystickPatchBodyTests
{
	[Fact]
	public void TryComputeMovement_WhenNotActive_ReturnsFalse()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		movement.SetupGet(x => x.IsActive).Returns(false);
		var body = new KeyboardJoystickPatchBody(movement.Object);

		// Act
		bool moving = body.TryComputeMovement(true, 0.0f, 0.0f, 0.016f, out float dx, out float dy);

		// Assert
		Assert.False(moving);
		Assert.Equal(0.0f, dx, 3);
		Assert.Equal(0.0f, dy, 3);
	}

	[Fact]
	public void TryComputeMovement_WhenCannotMove_ReturnsFalseWithoutStoppingEmulator()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		movement.SetupGet(x => x.IsActive).Returns(true);
		var body = new KeyboardJoystickPatchBody(movement.Object);

		// Act
		bool moving = body.TryComputeMovement(false, 0.0f, 0.0f, 0.016f, out float dx, out float dy);

		// Assert
		Assert.False(moving);
		Assert.Equal(0.0f, dx, 3);
		Assert.Equal(0.0f, dy, 3);
		movement.Verify(x => x.Stop(), Times.Never);
	}

	[Fact]
	public void TryComputeMovement_WhenCanMoveAndStepSucceeds_ReturnsTrueWithDirection()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		movement.SetupGet(x => x.IsActive).Returns(true);
		float expectedX = 0.6f;
		float expectedY = 0.8f;
		movement
			.Setup(x => x.TryStep(1.0f, 2.0f, 0.016f, out expectedX, out expectedY))
			.Returns(true);
		var body = new KeyboardJoystickPatchBody(movement.Object);

		// Act
		bool moving = body.TryComputeMovement(true, 1.0f, 2.0f, 0.016f, out float dx, out float dy);

		// Assert
		Assert.True(moving);
		Assert.Equal(0.6f, dx, 3);
		Assert.Equal(0.8f, dy, 3);
	}

	[Fact]
	public void TryComputeMovement_WhenCanMoveAndStepReturnsFalse_ReturnsFalse()
	{
		// Arrange
		var movement = new Mock<IMovementEmulatorState>();
		movement.SetupGet(x => x.IsActive).Returns(true);
		float outX = 0.0f;
		float outY = 0.0f;
		movement
			.Setup(x => x.TryStep(1.0f, 2.0f, 0.016f, out outX, out outY))
			.Returns(false);
		var body = new KeyboardJoystickPatchBody(movement.Object);

		// Act
		bool moving = body.TryComputeMovement(true, 1.0f, 2.0f, 0.016f, out float dx, out float dy);

		// Assert
		Assert.False(moving);
		Assert.Equal(0.0f, dx, 3);
		Assert.Equal(0.0f, dy, 3);
	}
}
