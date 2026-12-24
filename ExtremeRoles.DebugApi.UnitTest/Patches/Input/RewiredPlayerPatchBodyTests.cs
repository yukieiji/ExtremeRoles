using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using Moq;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Patches.Input;

public sealed class RewiredPlayerPatchBodyTests
{
	[Theory]
	[InlineData(true, true, false, false, true)]
	[InlineData(false, true, false, false, true)]
	[InlineData(false, false, true, true, false)]
	[InlineData(true, false, true, false, true)]
	[InlineData(true, false, false, true, true)]
	[InlineData(true, false, false, false, false)]
	public void ResolveGetButton_ReturnsExpectedResult(
		bool isTargetPlayer,
		bool originalResult,
		bool vkAction,
		bool movementPressed,
		bool expected)
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		vk.Setup(x => x.GetAction(40)).Returns(vkAction);
		var movement = new Mock<IMovementEmulatorState>();
		movement.Setup(x => x.IsMovementActionPressed(40)).Returns(movementPressed);
		var body = new RewiredPlayerPatchBody(vk.Object, movement.Object);

		// Act
		bool result = body.ResolveGetButton(40, isTargetPlayer, originalResult);

		// Assert
		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(false, true, false, true)]
	[InlineData(false, false, true, false)]
	[InlineData(true, false, true, true)]
	[InlineData(true, false, false, false)]
	public void ResolveGetButtonDown_ReturnsExpectedResult(
		bool isTargetPlayer,
		bool originalResult,
		bool vkActionDown,
		bool expected)
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		vk.Setup(x => x.GetActionDown(5)).Returns(vkActionDown);
		var movement = new Mock<IMovementEmulatorState>();
		var body = new RewiredPlayerPatchBody(vk.Object, movement.Object);

		// Act
		bool result = body.ResolveGetButtonDown(5, isTargetPlayer, originalResult);

		// Assert
		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(false, true, false, true)]
	[InlineData(false, false, true, false)]
	[InlineData(true, false, true, true)]
	[InlineData(true, false, false, false)]
	public void ResolveGetButtonUp_ReturnsExpectedResult(
		bool isTargetPlayer,
		bool originalResult,
		bool vkActionUp,
		bool expected)
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		vk.Setup(x => x.GetActionUp(5)).Returns(vkActionUp);
		var movement = new Mock<IMovementEmulatorState>();
		var body = new RewiredPlayerPatchBody(vk.Object, movement.Object);

		// Act
		bool result = body.ResolveGetButtonUp(5, isTargetPlayer, originalResult);

		// Assert
		Assert.Equal(expected, result);
	}
}
