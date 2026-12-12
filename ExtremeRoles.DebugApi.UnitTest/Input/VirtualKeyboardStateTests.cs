using ExtremeRoles.DebugApi.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class VirtualKeyboardStateTests
{
	[Fact]
	public void TapKey_TransitionsDownHoldThenUp()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Tap, null);

		// Act & Assert - Frame 1 (Down + Hold)
		bool down1 = kb.GetKeyDown(102);
		bool held1 = kb.GetKey(102);
		bool up1 = kb.GetKeyUp(102);
		Assert.True(down1);
		Assert.True(held1);
		Assert.False(up1);

		// Act - Frame 2 (Up)
		kb.Tick(0.016f);
		bool down2 = kb.GetKeyDown(102);
		bool held2 = kb.GetKey(102);
		bool up2 = kb.GetKeyUp(102);
		Assert.False(down2);
		Assert.False(held2);
		Assert.True(up2);

		// Act - Frame 3 (Cleared)
		kb.Tick(0.016f);
		bool up3 = kb.GetKeyUp(102);
		Assert.False(up3);
	}

	[Fact]
	public void HoldKeyWithDuration_ExpiresAfterDuration()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressAction(5, VirtualKeyMode.Hold, 0.5f);

		// Act - Tick 0.3s
		kb.Tick(0.3f);
		bool heldMid = kb.GetAction(5);
		bool downMid = kb.GetActionDown(5);

		// Assert
		Assert.True(heldMid);
		Assert.False(downMid);

		// Act - Tick 0.25s (expired)
		kb.Tick(0.25f);
		bool heldEnd = kb.GetAction(5);
		bool upEnd = kb.GetActionUp(5);

		// Assert
		Assert.False(heldEnd);
		Assert.True(upEnd);
	}

	[Fact]
	public void ReleaseAndClearAll_ClearsActiveEntries()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(113, VirtualKeyMode.Hold, null);
		kb.PressAction(10, VirtualKeyMode.Hold, null);

		// Act
		kb.ReleaseKey(113);
		bool keyHeldAfterRelease = kb.GetKey(113);
		bool keyUpAfterRelease = kb.GetKeyUp(113);
		int activeActionsBeforeClear = kb.GetActiveActions().Count;

		kb.ClearAll();
		int activeActionsAfterClear = kb.GetActiveActions().Count;

		// Assert
		Assert.False(keyHeldAfterRelease);
		Assert.True(keyUpAfterRelease);
		Assert.Equal(1, activeActionsBeforeClear);
		Assert.Equal(0, activeActionsAfterClear);
	}
}
