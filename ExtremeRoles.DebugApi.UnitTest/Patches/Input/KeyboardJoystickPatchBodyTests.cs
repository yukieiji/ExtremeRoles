using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Patches.Input;

public sealed class KeyboardJoystickPatchBodyTests
{
	[Fact]
	public void TryComputeMovement_WhenCannotMove_StopsEmulatorAndReturnsFalse()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		var movement = new MovementEmulatorState();
		movement.StartDirection(1.0f, 0.0f, 1.0f);
		var body = new KeyboardJoystickPatchBody(kb, movement);

		// Act
		bool moving = body.TryComputeMovement(false, 0.0f, 0.0f, 0.016f, out float dx, out float dy);

		// Assert
		Assert.False(moving);
		Assert.Equal(0.0f, dx, 3);
		Assert.Equal(0.0f, dy, 3);
		Assert.False(movement.IsActive);
	}

	[Fact]
	public void OnUpdatePrefix_TicksVirtualKeyboard()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Tap, null);
		var movement = new MovementEmulatorState();
		var body = new KeyboardJoystickPatchBody(kb, movement);

		// Act
		body.OnUpdatePrefix(0.016f);
		bool up = kb.GetKeyUp(102);

		// Assert
		Assert.True(up);
	}
}
