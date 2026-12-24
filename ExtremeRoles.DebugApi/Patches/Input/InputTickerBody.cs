using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Patches.Input;

#nullable enable

internal sealed class InputTickerBody(
	IVirtualKeyboardState virtualKeyboard,
	ITestRunnerController testRunnerController)
{
	private readonly IVirtualKeyboardState virtualKeyboard = virtualKeyboard;
	private readonly ITestRunnerController testRunnerController = testRunnerController;

	public void OnLateUpdate(float deltaTime)
	{
		this.virtualKeyboard.Tick(deltaTime);
		this.testRunnerController.Tick();
	}
}
