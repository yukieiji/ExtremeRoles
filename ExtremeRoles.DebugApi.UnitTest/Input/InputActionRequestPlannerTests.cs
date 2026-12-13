using ExtremeRoles.DebugApi.Input;
using Moq;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class InputActionRequestPlannerTests
{
	[Theory]
	[InlineData(null, "Tap")]
	[InlineData("", "Tap")]
	[InlineData("tap", "Tap")]
	[InlineData("HOLD", "Hold")]
	[InlineData("Release", "Release")]
	public void TryParseMode_ValidMode_ReturnsTrue(string? rawMode, string expectedModeName)
	{
		// Arrange
		string? input = rawMode;

		// Act
		bool ok = InputActionRequestPlanner.TryParseMode(input, out InputKeyOperationMode mode, out string error);
		string actualModeName = mode.ToString();

		// Assert
		Assert.True(ok);
		Assert.Equal(expectedModeName, actualModeName);
		Assert.Equal(string.Empty, error);
	}

	[Fact]
	public void TryParseMode_UnknownMode_ReturnsFalse()
	{
		// Arrange
		string input = "double_tap";

		// Act
		bool ok = InputActionRequestPlanner.TryParseMode(input, out InputKeyOperationMode _, out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}

	[Fact]
	public void TryExecute_DuplicateActionIds_DeduplicatesPressActionCalls()
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		var planner = new InputActionRequestPlanner(vk.Object);

		// Act
		bool ok = planner.TryExecute(
			InputKeyOperationMode.Tap,
			102,
			10,
			[10, 20],
			null,
			out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		vk.Verify(x => x.PressKey(102, VirtualKeyMode.Tap, null), Times.Once);
		vk.Verify(x => x.PressAction(10, VirtualKeyMode.Tap, null), Times.Once);
		vk.Verify(x => x.PressAction(20, VirtualKeyMode.Tap, null), Times.Once);
	}

	[Theory]
	[InlineData(1.5f)]
	[InlineData(null)]
	public void TryExecute_HoldWithValidDuration_CallsHoldPress(float? duration)
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		var planner = new InputActionRequestPlanner(vk.Object);

		// Act
		bool ok = planner.TryExecute(
			InputKeyOperationMode.Hold,
			null,
			15,
			[],
			duration,
			out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		vk.Verify(x => x.PressKey(It.IsAny<int>(), It.IsAny<VirtualKeyMode>(), It.IsAny<float?>()), Times.Never);
		vk.Verify(x => x.PressAction(15, VirtualKeyMode.Hold, duration), Times.Once);
	}

	[Fact]
	public void TryExecute_ReleaseMode_DeduplicatesReleaseCalls()
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		var planner = new InputActionRequestPlanner(vk.Object);

		// Act
		bool ok = planner.TryExecute(
			InputKeyOperationMode.Release,
			102,
			10,
			[10],
			null,
			out string error);

		// Assert
		Assert.True(ok);
		Assert.Equal(string.Empty, error);
		vk.Verify(x => x.ReleaseKey(102), Times.Once);
		vk.Verify(x => x.ReleaseAction(10), Times.Once);
	}

	[Theory]
	[InlineData(0.0f)]
	[InlineData(-1.0f)]
	[InlineData(float.NaN)]
	public void TryExecute_HoldWithInvalidDuration_ReturnsFalse(float duration)
	{
		// Arrange
		var vk = new Mock<IVirtualKeyboardState>();
		var planner = new InputActionRequestPlanner(vk.Object);

		// Act
		bool ok = planner.TryExecute(
			InputKeyOperationMode.Hold,
			102,
			null,
			[],
			duration,
			out string error);

		// Assert
		Assert.False(ok);
		Assert.NotEmpty(error);
	}
}
