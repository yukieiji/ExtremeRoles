using ExtremeRoles.DebugApi.Input;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

internal sealed class RewiredPlayerPatchBody(
	IVirtualKeyboardState virtualKeyboard,
	IMovementEmulatorState movementEmulator)
{
	private readonly IVirtualKeyboardState virtualKeyboard = virtualKeyboard;
	private readonly IMovementEmulatorState movementEmulator = movementEmulator;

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
