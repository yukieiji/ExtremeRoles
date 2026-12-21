using Xunit;

using ExtremeRoles.Roles.Solo.Crewmate.CatPilgrim;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate.CatPilgrim;

public sealed class CatPilgrimStatusModelTests
{
	private static CatPilgrimConfig createConfig(
		float awakeTaskGage,
		float abilityAwakeTaskGage,
		float activeTime,
		int maxKillCount)
	{
		return new CatPilgrimConfig(
			AwakeTaskGage: awakeTaskGage,
			AbilityAwakeTaskGage: abilityAwakeTaskGage,
			ReviveDelayTime: 10.0f,
			ActiveTime: activeTime,
			MoveSpeed: 1.5f,
			MaxKillCount: maxKillCount,
			KillRange: 0,
			AwakeHasOtherVision: false,
			ReviveHasOtherVision: false,
			ReviveVision: 2.0f,
			ReviveApplyEnvironmentVisionEffect: true);
	}

	[Fact]
	public void Constructor_WhenThresholdsArePositive_StartsUnawakenedAndBeforeAbilityAwake()
	{
		// Arrange
		var config = createConfig(0.5f, 0.7f, 10.0f, 1);

		// Act
		var status = new CatPilgrimStatusModel(config);

		// Assert
		Assert.False(status.IsAwake);
		Assert.Equal(RevivePhase.BeforeAbilityAwake, status.Phase);
		Assert.False(status.CanKill);
		Assert.False(status.IsBlockInfo);
	}

	[Fact]
	public void Constructor_WhenThresholdsAreZero_StartsAwakenedAndReady()
	{
		// Arrange
		var config = createConfig(0.0f, 0.0f, 10.0f, 1);

		// Act
		var status = new CatPilgrimStatusModel(config);

		// Assert
		Assert.True(status.IsAwake);
		Assert.Equal(RevivePhase.Ready, status.Phase);
	}

	[Theory]
	[InlineData(0.49f, false, false)]
	[InlineData(0.5f, true, true)]
	[InlineData(0.8f, true, true)]
	public void TryAwake_EvaluatesTaskGageAgainstThreshold(
		float taskGage,
		bool expectedResult,
		bool expectedAwake)
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.7f, 10.0f, 1));

		// Act
		bool result = status.TryAwake(taskGage);

		// Assert
		Assert.Equal(expectedResult, result);
		Assert.Equal(expectedAwake, status.IsAwake);
	}

	[Fact]
	public void TryAwake_WhenAlreadyAwake_ReturnsFalse()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.7f, 10.0f, 1));
		status.TryAwake(0.5f);

		// Act
		bool result = status.TryAwake(1.0f);

		// Assert
		Assert.False(result);
		Assert.True(status.IsAwake);
	}

	[Theory]
	[InlineData(0.69f, false, RevivePhase.BeforeAbilityAwake)]
	[InlineData(0.7f, true, RevivePhase.Ready)]
	[InlineData(1.0f, true, RevivePhase.Ready)]
	public void TryPromoteToReady_EvaluatesTaskGageAgainstThreshold(
		float taskGage,
		bool expectedResult,
		RevivePhase expectedPhase)
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.7f, 10.0f, 1));

		// Act
		bool result = status.TryPromoteToReady(taskGage);

		// Assert
		Assert.Equal(expectedResult, result);
		Assert.Equal(expectedPhase, status.Phase);
	}

	[Fact]
	public void TryPromoteToReady_WhenNotBeforeAbilityAwake_ReturnsFalse()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.7f, 10.0f, 1));
		status.Consume();

		// Act
		bool result = status.TryPromoteToReady(1.0f);

		// Assert
		Assert.False(result);
		Assert.Equal(RevivePhase.Consumed, status.Phase);
	}

	[Fact]
	public void StartWaitingToRevive_WhenReady_TransitionsToWaitingAndBlocksInfo()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 10.0f, 1));

		// Act
		status.StartWaitingToRevive();

		// Assert
		Assert.Equal(RevivePhase.WaitingToRevive, status.Phase);
		Assert.True(status.IsBlockInfo);
	}

	[Fact]
	public void StartWaitingToRevive_WhenBeforeAbilityAwake_DoesNotTransition()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.7f, 10.0f, 1));

		// Act
		status.StartWaitingToRevive();

		// Assert
		Assert.Equal(RevivePhase.BeforeAbilityAwake, status.Phase);
		Assert.False(status.IsBlockInfo);
	}

	[Fact]
	public void StartHaunting_WhenWaiting_InitializesTimerAndKillCount()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 12.0f, 2));
		status.StartWaitingToRevive();

		// Act
		status.StartHaunting();

		// Assert
		Assert.Equal(RevivePhase.Haunting, status.Phase);
		Assert.Equal(12.0f, status.RemainingHauntTime);
		Assert.Equal(2, status.RemainingKillCount);
		Assert.True(status.CanKill);
		Assert.False(status.IsBlockInfo);
	}

	[Fact]
	public void StartHaunting_WhenNotWaiting_DoesNotTransition()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 12.0f, 2));

		// Act
		status.StartHaunting();

		// Assert
		Assert.Equal(RevivePhase.Ready, status.Phase);
		Assert.False(status.CanKill);
	}

	[Fact]
	public void TryConsumeKill_WhenHauntingWithKillsLeft_DecrementsCount()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 10.0f, 1));
		status.StartWaitingToRevive();
		status.StartHaunting();

		// Act
		bool consumed = status.TryConsumeKill();

		// Assert
		Assert.True(consumed);
		Assert.Equal(0, status.RemainingKillCount);
		Assert.False(status.CanKill);
	}

	[Fact]
	public void TryConsumeKill_WhenNoKillsLeft_ReturnsFalse()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 10.0f, 1));
		status.StartWaitingToRevive();
		status.StartHaunting();
		status.TryConsumeKill();

		// Act
		bool consumed = status.TryConsumeKill();

		// Assert
		Assert.False(consumed);
		Assert.Equal(0, status.RemainingKillCount);
	}

	[Fact]
	public void TickHauntTimer_WhenNotExpired_DecrementsAndReturnsFalse()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 10.0f, 1));
		status.StartWaitingToRevive();
		status.StartHaunting();

		// Act
		bool expired = status.TickHauntTimer(3.5f);

		// Assert
		Assert.False(expired);
		Assert.Equal(6.5f, status.RemainingHauntTime);
	}

	[Fact]
	public void TickHauntTimer_WhenExpired_ClampsToZeroAndReturnsTrue()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 10.0f, 1));
		status.StartWaitingToRevive();
		status.StartHaunting();

		// Act
		bool expired = status.TickHauntTimer(12.0f);

		// Assert
		Assert.True(expired);
		Assert.Equal(0.0f, status.RemainingHauntTime);
	}

	[Fact]
	public void TickHauntTimer_WhenNotHaunting_ReturnsFalse()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 10.0f, 1));

		// Act
		bool expired = status.TickHauntTimer(10.0f);

		// Assert
		Assert.False(expired);
	}

	[Fact]
	public void Consume_ResetsRemainingTimeAndKillsAndSetsPhaseConsumed()
	{
		// Arrange
		var status = new CatPilgrimStatusModel(createConfig(0.5f, 0.0f, 10.0f, 2));
		status.StartWaitingToRevive();
		status.StartHaunting();

		// Act
		status.Consume();

		// Assert
		Assert.Equal(RevivePhase.Consumed, status.Phase);
		Assert.Equal(0.0f, status.RemainingHauntTime);
		Assert.Equal(0, status.RemainingKillCount);
		Assert.False(status.CanKill);
		Assert.False(status.IsBlockInfo);
	}
}
