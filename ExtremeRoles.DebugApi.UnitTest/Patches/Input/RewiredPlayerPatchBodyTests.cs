using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Patches.Input;

public sealed class RewiredPlayerPatchBodyTests
{
	[Fact]
	public void ResolveGetButton_WhenTargetPlayerAndMovementActive_ReturnsTrue()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		var movement = new MovementEmulatorState();
		movement.StartDirection(1.0f, 0.0f, 1.0f);
		var body = new RewiredPlayerPatchBody(kb, movement);

		// Act
		bool right = body.ResolveGetButton(MovementEmulatorState.RewiredRightActionId, true, false);
		bool notTarget = body.ResolveGetButton(MovementEmulatorState.RewiredRightActionId, false, false);

		// Assert
		Assert.True(right);
		Assert.False(notTarget);
	}
}
