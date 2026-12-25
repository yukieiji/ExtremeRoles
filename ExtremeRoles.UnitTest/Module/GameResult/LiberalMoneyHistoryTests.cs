using System;
using System.Collections.Generic;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using Xunit;

using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.GameResult;

using PlayerStatus = ExtremeRoles.Module.ExtremeShipStatus.ExtremeShipStatus.PlayerStatus;

#nullable enable

namespace ExtremeRoles.UnitTest.Module.GameResult;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LiberalMoneyHistoryTests : IDisposable
{
	private static readonly FieldInfo historyField = typeof(LiberalMoneyHistory)
		.GetField("history", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly MockDestroyableSingletonget_InstanceHelper<TranslationController>? previousTranslationHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>? previousTranslationExistsHelper;

	public LiberalMoneyHistoryTests()
	{
		this.previousTranslationHelper = MockDestroyableSingletonget_InstanceHelper<TranslationController>.Instance;
		this.previousTranslationExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>.Instance;

		try
		{
			clearHistory();
			MockSetupHelper.SetupUnityCommonMocks();
			MockSetupHelper.SetupPaletteHelpers();
			Mock<TranslationController> mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
			mockTranslation
				.Setup(t => t.GetString(
					It.IsAny<string>(),
					It.IsAny<string>(),
					It.IsAny<Il2CppReferenceArray<Il2CppSystem.Object>>()))
				.Returns((string id, string defaultStr, Il2CppReferenceArray<Il2CppSystem.Object> _) => defaultStr ?? id);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		clearHistory();
		MockDestroyableSingletonget_InstanceHelper<TranslationController>.Instance = this.previousTranslationHelper!;
		MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>.Instance = this.previousTranslationExistsHelper!;
	}

	private static void clearHistory()
	{
		if (historyField.GetValue(null) is Queue<LiberalMoneyHistory.MoneyHistory> queue)
		{
			queue.Clear();
		}
	}

	private static int getHistoryCount()
	{
		if (historyField.GetValue(null) is Queue<LiberalMoneyHistory.MoneyHistory> queue)
		{
			return queue.Count;
		}
		return -1;
	}

	[Fact]
	public void Add_And_SummaryBuilder_Build_AppendsPositiveLineWithCeil()
	{
		// Arrange
		LiberalMoneyHistory.Add(new LiberalMoneyHistory.MoneyHistory(LiberalMoneyHistory.Reason.AddOnKill, 1, 9.2f));
		SummaryTextBuilder textBuilder = new("testHeader");
		Dictionary<byte, FinalSummary.PlayerSummary> summaries = new()
		{
			[1] = new FinalSummary.PlayerSummary(1, "Player1", null!, null!, 5, 5, PlayerStatus.Alive),
		};

		// Act
		using (LiberalMoneyHistory.SummaryBuilder builder = LiberalMoneyHistory.CreateBuiler(textBuilder))
		{
			builder.Build(summaries);
		}
		string result = textBuilder.ToString();

		// Assert
		Assert.Contains("Player1", result);
		Assert.Contains("+10", result);
		Assert.Contains(LiberalMoneyHistory.Reason.AddOnKill.ToString(), result);
	}

	[Theory]
	[InlineData(0f, "0")]
	[InlineData(-4.7f, "-4")]
	public void SummaryBuilder_Build_WhenAmountNotPositive_OmitsPlusSign(float amount, string expectedText)
	{
		// Arrange
		LiberalMoneyHistory.Add(new LiberalMoneyHistory.MoneyHistory(LiberalMoneyHistory.Reason.SelfBomb, 2, amount));
		SummaryTextBuilder textBuilder = new("testHeader");
		Dictionary<byte, FinalSummary.PlayerSummary> summaries = new()
		{
			[2] = new FinalSummary.PlayerSummary(2, "Player2", null!, null!, 1, 1, PlayerStatus.Dead),
		};

		// Act
		using (LiberalMoneyHistory.SummaryBuilder builder = LiberalMoneyHistory.CreateBuiler(textBuilder))
		{
			builder.Build(summaries);
		}
		string result = textBuilder.ToString();

		// Assert
		Assert.Contains($": {expectedText} (", result);
		Assert.DoesNotContain($"+{expectedText}", result);
	}

	[Fact]
	public void SummaryBuilder_Build_WhenPlayerMissing_StopsWithoutAppending()
	{
		// Arrange
		LiberalMoneyHistory.Add(new LiberalMoneyHistory.MoneyHistory(LiberalMoneyHistory.Reason.AddOnTask, 99, 5f));
		LiberalMoneyHistory.Add(new LiberalMoneyHistory.MoneyHistory(LiberalMoneyHistory.Reason.AddOnKill, 1, 10f));
		SummaryTextBuilder textBuilder = new("testHeader");
		Dictionary<byte, FinalSummary.PlayerSummary> summaries = new()
		{
			[1] = new FinalSummary.PlayerSummary(1, "Player1", null!, null!, 5, 5, PlayerStatus.Alive),
		};

		// Act
		LiberalMoneyHistory.SummaryBuilder builder = LiberalMoneyHistory.CreateBuiler(textBuilder);
		builder.Build(summaries);
		string result = textBuilder.ToString();
		int remainingBeforeDispose = getHistoryCount();
		builder.Dispose();
		int remainingAfterDispose = getHistoryCount();

		// Assert
		Assert.DoesNotContain("Player1", result);
		Assert.Equal(1, remainingBeforeDispose);
		Assert.Equal(0, remainingAfterDispose);
	}
}
