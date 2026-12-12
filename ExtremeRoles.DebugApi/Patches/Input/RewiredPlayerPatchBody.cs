using ExtremeRoles.DebugApi.Input;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

public sealed class RewiredPlayerPatchBody(
	VirtualKeyboardState virtualKeyboard,
	MovementEmulatorState movementEmulator)
{
	private readonly VirtualKeyboardState virtualKeyboard = virtualKeyboard;
	private readonly MovementEmulatorState movementEmulator = movementEmulator;

	public bool ResolveGetButton(int actionId, bool isTargetPlayer, bool originalResult)
	{
		if (originalResult || !isTargetPlayer)
		{
			return originalResult;
		}
		return this.virtualKeyboard.GetAction(actionId) ||
			this.movementEmulator.IsMovementActionPressed(actionId);
	}

	public bool ResolveGetButtonDown(int actionId, bool isTargetPlayer, bool originalResult)
	{
		if (originalResult || !isTargetPlayer)
		{
			return originalResult;
		}
		return this.virtualKeyboard.GetActionDown(actionId);
	}

	public bool ResolveGetButtonUp(int actionId, bool isTargetPlayer, bool originalResult)
	{
		if (originalResult || !isTargetPlayer)
		{
			return originalResult;
		}
		return this.virtualKeyboard.GetActionUp(actionId);
	}
}
