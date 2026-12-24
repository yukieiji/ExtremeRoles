using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.DebugApi.Patches.Input;
using Moq;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Patches.Input;

public sealed class UnityInputPatchBodyTests
{
	[Theory]
	[InlineData(true, false, true)]
	[InlineData(false, true, true)]
	[InlineData(false, false, false)]
	public void ResolveGetKey_ReturnsExpectedResult(bool originalResult, bool vkHeld, bool expected)
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		vk.Setup(x => x.GetKey(102)).Returns(vkHeld);
		var body = new UnityInputPatchBody(vk.Object);

		// Act
		bool result = body.ResolveGetKey(102, originalResult);

		// Assert
		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(true, false, true)]
	[InlineData(false, true, true)]
	[InlineData(false, false, false)]
	public void ResolveGetKeyDown_ReturnsExpectedResult(bool originalResult, bool vkDown, bool expected)
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		vk.Setup(x => x.GetKeyDown(102)).Returns(vkDown);
		var body = new UnityInputPatchBody(vk.Object);

		// Act
		bool result = body.ResolveGetKeyDown(102, originalResult);

		// Assert
		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(true, false, true)]
	[InlineData(false, true, true)]
	[InlineData(false, false, false)]
	public void ResolveGetKeyUp_ReturnsExpectedResult(bool originalResult, bool vkUp, bool expected)
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		vk.Setup(x => x.GetKeyUp(102)).Returns(vkUp);
		var body = new UnityInputPatchBody(vk.Object);

		// Act
		bool result = body.ResolveGetKeyUp(102, originalResult);

		// Assert
		Assert.Equal(expected, result);
	}
}
