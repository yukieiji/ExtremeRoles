using ExtremeRoles.DebugApi.Input;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

public sealed class KeyboardJoystickPatchBody(
	VirtualKeyboardState virtualKeyboard,
	MovementEmulatorState movementEmulator)
{
	private readonly VirtualKeyboardState virtualKeyboard = virtualKeyboard;
	private readonly MovementEmulatorState movementEmulator = movementEmulator;

	public void OnUpdatePrefix(float deltaTime)
	{
		this.virtualKeyboard.Tick(deltaTime);
	}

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

		if (!this.movementEmulator.IsActive)
		{
			return false;
		}

		if (!canMove)
		{
			this.movementEmulator.Stop();
			return false;
		}

		return this.movementEmulator.TryStep(currentX, currentY, deltaTime, out dirX, out dirY);
	}
}
