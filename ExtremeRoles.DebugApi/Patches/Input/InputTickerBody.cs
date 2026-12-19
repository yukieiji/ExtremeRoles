using ExtremeRoles.DebugApi.Input;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

internal sealed class InputTickerBody(IVirtualKeyboardState virtualKeyboard)
{
	private readonly IVirtualKeyboardState virtualKeyboard = virtualKeyboard;

	public void OnLateUpdate(float deltaTime)
	{
		this.virtualKeyboard.Tick(deltaTime);
	}
}
