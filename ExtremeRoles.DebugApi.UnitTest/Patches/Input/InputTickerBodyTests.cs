using Moq;
using Xunit;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.UnitTest.Patches.Input;

public sealed class InputTickerBodyTests
{
	[Fact]
	public void OnLateUpdate_CallsVirtualKeyboardTickAndTestRunnerTick()
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		var testRunner = new Mock<ITestRunnerController>();
		var body = new InputTickerBody(vk.Object, testRunner.Object);

		// Act
		body.OnLateUpdate(0.016f);

		// Assert
		vk.Verify(x => x.Tick(0.016f), Times.Once);
		testRunner.Verify(x => x.Tick(), Times.Once);
	}
}
