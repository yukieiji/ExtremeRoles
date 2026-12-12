using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Patches.Input;

public sealed class UnityInputPatchBodyTests
{
	[Fact]
	public void ResolveGetKey_WhenVirtualPressed_ReturnsTrue()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Tap, null);
		var body = new UnityInputPatchBody(kb);

		// Act
		bool down = body.ResolveGetKeyDown(102, false);
		bool held = body.ResolveGetKey(102, false);
		bool up = body.ResolveGetKeyUp(102, false);

		// Assert
		Assert.True(down);
		Assert.True(held);
		Assert.False(up);
	}

	[Fact]
	public void ResolveGetKey_WhenOriginalIsTrue_PreservesTrue()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		var body = new UnityInputPatchBody(kb);

		// Act
		bool result = body.ResolveGetKey(99, true);

		// Assert
		Assert.True(result);
	}
}
