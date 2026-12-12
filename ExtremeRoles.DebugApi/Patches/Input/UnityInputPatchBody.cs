using ExtremeRoles.DebugApi.Input;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

public sealed class UnityInputPatchBody(VirtualKeyboardState virtualKeyboard)
{
	private readonly VirtualKeyboardState virtualKeyboard = virtualKeyboard;

	public bool ResolveGetKey(int keyCode, bool originalResult)
	{
		if (originalResult)
		{
			return true;
		}
		return this.virtualKeyboard.GetKey(keyCode);
	}

	public bool ResolveGetKeyDown(int keyCode, bool originalResult)
	{
		if (originalResult)
		{
			return true;
		}
		return this.virtualKeyboard.GetKeyDown(keyCode);
	}

	public bool ResolveGetKeyUp(int keyCode, bool originalResult)
	{
		if (originalResult)
		{
			return true;
		}
		return this.virtualKeyboard.GetKeyUp(keyCode);
	}
}
