using Xunit;

using ExtremeRoles.Roles.Solo.Impostor.Flasher;

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor.Flasher;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class FlasherScreenEffectTests
{
	public FlasherScreenEffectTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupMathfHelpers();
	}

	[Theory]
	[InlineData(0.0f, 0.0f, true)]
	[InlineData(0.5f, 0.0f, true)]
	[InlineData(0.0f, 1.0f, false)]
	[InlineData(0.99f, 1.0f, false)]
	[InlineData(1.0f, 1.0f, true)]
	[InlineData(1.5f, 1.0f, true)]
	public void IsAfterglowFinished_BecomesTrueWhenElapsedReachesLimit(
		float elapsed, float afterglowTime, bool expected)
	{
		// Arrange & Act
		bool finished = FlasherScreenTimeline.IsAfterglowFinished(elapsed, afterglowTime);

		// Assert
		Assert.Equal(expected, finished);
	}

	[Theory]
	[InlineData(0.0f, 1.0f, 0.6f)]
	[InlineData(0.5f, 1.0f, 0.3f)]
	[InlineData(0.25f, 1.0f, 0.45f)]
	public void GetAfterglowAlpha_DecaysLinearly(
		float elapsed, float afterglowTime, float expected)
	{
		// Arrange & Act
		float alpha = FlasherScreenTimeline.GetAfterglowAlpha(elapsed, afterglowTime);

		// Assert
		Assert.Equal(expected, alpha, 3);
	}

	[Theory]
	[InlineData(1.0f, 1.0f)]
	[InlineData(2.0f, 1.0f)]
	[InlineData(0.5f, 0.0f)]
	public void GetAfterglowAlpha_IsZeroWhenFinished(
		float elapsed, float afterglowTime)
	{
		// Arrange & Act
		float alpha = FlasherScreenTimeline.GetAfterglowAlpha(elapsed, afterglowTime);

		// Assert
		Assert.Equal(0.0f, alpha, 3);
	}

	[Fact]
	public void GetAfterglowShakeOffset_IsMaxDistanceAtStart()
	{
		// Arrange & Act
		(float X, float Y) offset =
			FlasherScreenTimeline.GetAfterglowShakeOffset(0.0f, 1.0f);

		// Assert
		Assert.Equal(FlasherScreenTimeline.MaxShakeDistance, offset.X, 3);
		Assert.Equal(0.0f, offset.Y, 3);
	}

	[Fact]
	public void GetAfterglowShakeOffset_StaysConstantWithinSameStep()
	{
		// Arrange
		const float AfterglowTime = 1.5f;

		// Act
		(float X, float Y) first =
			FlasherScreenTimeline.GetAfterglowShakeOffset(0.15f, AfterglowTime);
		(float X, float Y) second =
			FlasherScreenTimeline.GetAfterglowShakeOffset(0.20f, AfterglowTime);

		// Assert
		Assert.Equal(first.X, second.X, 3);
		Assert.Equal(first.Y, second.Y, 3);
	}

	[Theory]
	[InlineData(0.0f, 1.5f, 1.0f, 0.0f)]
	[InlineData(0.15f, 1.5f, -1.0f, 1.0f)]
	[InlineData(0.30f, 1.5f, 1.0f, 0.0f)]
	[InlineData(0.45f, 1.5f, -1.0f, -1.0f)]
	public void GetAfterglowShakeOffset_StepsWithQuadraticDecayAndAlternatingDirections(
		float elapsed, float afterglowTime, float expectedSignX, float expectedSignY)
	{
		// Arrange
		float progress = elapsed / afterglowTime;
		float remaining = 1.0f - progress;
		float expectedDecay = remaining * remaining;
		float expectedX = expectedSignX * FlasherScreenTimeline.MaxShakeDistance * expectedDecay;
		float expectedY = expectedSignY * FlasherScreenTimeline.VerticalMaxShakeDistance * expectedDecay;

		// Act
		(float X, float Y) offset =
			FlasherScreenTimeline.GetAfterglowShakeOffset(elapsed, afterglowTime);

		// Assert
		Assert.Equal(expectedX, offset.X, 3);
		Assert.Equal(expectedY, offset.Y, 3);
	}

	[Fact]
	public void GetAfterglowShakeOffset_DecaysRapidlyOverTime()
	{
		// Arrange
		const float AfterglowTime = 1.5f;

		// Act
		(float X, float Y) start =
			FlasherScreenTimeline.GetAfterglowShakeOffset(0.0f, AfterglowTime);
		(float X, float Y) middle =
			FlasherScreenTimeline.GetAfterglowShakeOffset(0.75f, AfterglowTime);
		float startMagnitude = (float)System.Math.Sqrt((start.X * start.X) + (start.Y * start.Y));
		float middleMagnitude = (float)System.Math.Sqrt((middle.X * middle.X) + (middle.Y * middle.Y));
		float ratio = middleMagnitude / startMagnitude;

		// Assert
		Assert.True(middleMagnitude > 0.0f);
		Assert.True(ratio < 0.30f);
	}

	[Theory]
	[InlineData(1.0f, 1.0f)]
	[InlineData(1.5f, 1.0f)]
	[InlineData(0.5f, 0.0f)]
	public void GetAfterglowShakeOffset_IsZeroWhenFinished(
		float elapsed, float afterglowTime)
	{
		// Arrange & Act
		(float X, float Y) offset =
			FlasherScreenTimeline.GetAfterglowShakeOffset(elapsed, afterglowTime);

		// Assert
		Assert.Equal(0.0f, offset.X, 3);
		Assert.Equal(0.0f, offset.Y, 3);
	}

	[Fact]
	public void StartAfterglow_WithoutStartHold_DoesNotRun()
	{
		// Arrange
		var effect = new FlasherScreenEffect();

		// Act
		effect.StartAfterglow(1.0f);

		// Assert
		Assert.False(effect.IsRunning);
	}

	[Fact]
	public void Stop_WithoutStartHold_DoesNotRun()
	{
		// Arrange
		var effect = new FlasherScreenEffect();

		// Act
		effect.Stop();

		// Assert
		Assert.False(effect.IsRunning);
	}
}
