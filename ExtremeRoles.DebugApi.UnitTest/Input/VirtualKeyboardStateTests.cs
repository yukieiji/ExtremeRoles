using System.Collections.Generic;

using ExtremeRoles.DebugApi.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class VirtualKeyboardStateTests
{
	[Fact]
	public void PressKey_Tap_IsDownAndHeldOnSameFrame()
	{
		// Arrange
		var kb = new VirtualKeyboardState();

		// Act
		kb.PressKey(102, VirtualKeyMode.Tap, null);
		bool down = kb.GetKeyDown(102);
		bool held = kb.GetKey(102);
		bool up = kb.GetKeyUp(102);

		// Assert
		Assert.True(down);
		Assert.True(held);
		Assert.False(up);
	}

	[Fact]
	public void Tick_FirstTickAfterTap_TransitionsToUp()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Tap, null);

		// Act
		kb.Tick(0.016f);
		bool downAfterFirstTick = kb.GetKeyDown(102);
		bool heldAfterFirstTick = kb.GetKey(102);
		bool upAfterFirstTick = kb.GetKeyUp(102);

		kb.Tick(0.016f);
		bool downAfterSecondTick = kb.GetKeyDown(102);
		bool heldAfterSecondTick = kb.GetKey(102);
		bool upAfterSecondTick = kb.GetKeyUp(102);

		// Assert
		Assert.True(downAfterFirstTick);
		Assert.True(heldAfterFirstTick);
		Assert.False(upAfterFirstTick);
		Assert.False(downAfterSecondTick);
		Assert.False(heldAfterSecondTick);
		Assert.True(upAfterSecondTick);
	}

	[Fact]
	public void Tick_SecondTickAfterTap_ClearsUpState()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Tap, null);
		kb.Tick(0.016f);
		kb.Tick(0.016f);

		// Act
		kb.Tick(0.016f);
		bool up = kb.GetKeyUp(102);

		// Assert
		Assert.False(up);
	}

	[Fact]
	public void PressAction_HoldWithDuration_RemainsHeldBeforeExpiry()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressAction(5, VirtualKeyMode.Hold, 0.5f);
		kb.Tick(0.016f);

		// Act
		kb.Tick(0.3f);
		bool held = kb.GetAction(5);
		bool down = kb.GetActionDown(5);

		// Assert
		Assert.True(held);
		Assert.False(down);
	}

	[Fact]
	public void PressAction_HoldWithDuration_ReleasesAfterExpiry()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressAction(5, VirtualKeyMode.Hold, 0.5f);
		kb.Tick(0.016f);

		// Act
		kb.Tick(0.6f);
		bool held = kb.GetAction(5);
		bool up = kb.GetActionUp(5);

		// Assert
		Assert.False(held);
		Assert.True(up);
	}

	[Fact]
	public void PressKey_HoldWithoutDuration_RemainsHeldAfterTicks()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Hold, null);

		// Act
		kb.Tick(10.0f);
		bool held = kb.GetKey(102);
		bool up = kb.GetKeyUp(102);

		// Assert
		Assert.True(held);
		Assert.False(up);
	}

	[Theory]
	[InlineData(float.NaN)]
	[InlineData(0.0f)]
	public void PressKey_HoldWithNonPositiveOrNonFiniteDuration_TreatsAsIndefinite(float duration)
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Hold, duration);

		// Act
		kb.Tick(1.0f);
		bool held = kb.GetKey(102);

		// Assert
		Assert.True(held);
	}

	[Fact]
	public void PressKey_WhenAlreadyPressed_RePressesDownState()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Hold, null);
		kb.Tick(0.1f);

		// Act
		kb.PressKey(102, VirtualKeyMode.Tap, null);
		bool down = kb.GetKeyDown(102);
		bool held = kb.GetKey(102);

		// Assert
		Assert.True(down);
		Assert.True(held);
	}

	[Fact]
	public void ReleaseAction_WhenPressed_SetsUpAndClearsHeld()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressAction(10, VirtualKeyMode.Hold, null);

		// Act
		kb.ReleaseAction(10);
		bool held = kb.GetAction(10);
		bool up = kb.GetActionUp(10);

		// Assert
		Assert.False(held);
		Assert.True(up);
	}

	[Fact]
	public void ReleaseKey_WhenNotPressed_LeavesStateFalse()
	{
		// Arrange
		var kb = new VirtualKeyboardState();

		// Act
		kb.ReleaseKey(999);
		bool up = kb.GetKeyUp(999);

		// Assert
		Assert.False(up);
	}

	[Fact]
	public void GetActiveKeysAndActions_WhenPressed_ReturnsActiveIds()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(113, VirtualKeyMode.Hold, null);
		kb.PressAction(10, VirtualKeyMode.Hold, null);

		// Act
		IReadOnlyList<int> activeKeys = kb.GetActiveKeys();
		IReadOnlyList<int> activeActions = kb.GetActiveActions();

		// Assert
		Assert.Equal([113], activeKeys);
		Assert.Equal([10], activeActions);
	}

	[Fact]
	public void ClearAll_RemovesAllActiveKeysAndActions()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(113, VirtualKeyMode.Hold, null);
		kb.PressAction(10, VirtualKeyMode.Hold, null);

		// Act
		kb.ClearAll();
		IReadOnlyList<int> activeKeys = kb.GetActiveKeys();
		IReadOnlyList<int> activeActions = kb.GetActiveActions();

		// Assert
		Assert.Empty(activeKeys);
		Assert.Empty(activeActions);
	}

	[Fact]
	public void Tick_WithNegativeDeltaTime_ClampsToZero()
	{
		// Arrange
		var kb = new VirtualKeyboardState();
		kb.PressKey(102, VirtualKeyMode.Hold, 0.5f);

		// Act
		kb.Tick(-1.0f);
		bool held = kb.GetKey(102);

		// Assert
		Assert.True(held);
	}
}
