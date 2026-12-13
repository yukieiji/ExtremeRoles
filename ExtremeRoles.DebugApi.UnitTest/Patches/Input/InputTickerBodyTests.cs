using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using Moq;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Patches.Input;

public sealed class InputTickerBodyTests
{
	[Fact]
	public void OnLateUpdate_CallsVirtualKeyboardTick()
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		var body = new InputTickerBody(vk.Object);

		// Act
		body.OnLateUpdate(0.016f);

		// Assert
		vk.Verify(x => x.Tick(0.016f), Times.Once);
	}
}
