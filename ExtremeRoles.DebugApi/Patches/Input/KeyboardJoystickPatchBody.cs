using ExtremeRoles.DebugApi.Input;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

internal sealed class KeyboardJoystickPatchBody(IMovementEmulatorState movementEmulator)
{
	private readonly IMovementEmulatorState movementEmulator = movementEmulator;

	public bool TryComputeMovement(
		bool canMove,
		float currentX,
		float currentY,
		float deltaTime,
		out float dirX,
		out float dirY)
	{
		dirX = 0.0f;
		dirY = 0.0f;

		if (!this.movementEmulator.IsActive || !canMove)
		{
			return false;
		}

		return this.movementEmulator.TryStep(currentX, currentY, deltaTime, out dirX, out dirY);
	}
}
