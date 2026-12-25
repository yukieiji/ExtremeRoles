using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TotoCalcioTests : IDisposable
{
	private readonly RoleTestContext context;

	public TotoCalcioTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Totocalcio);
		Totocalcio role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1.0f, role.Loader.GetValue<Totocalcio.TotocalcioOption, float>(Totocalcio.TotocalcioOption.Range), 2);
		Assert.Equal(3, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(80.0f, role.Loader.GetValue<Totocalcio.TotocalcioOption, float>(Totocalcio.TotocalcioOption.FinalCoolTime), 1);
	}

	[Fact]
	public void SetBetTarget_UpdatesNameTagAndModifiedWinPlayerAddsOnWin()
	{
		// Arrange
		Totocalcio role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();

		var (_, betInfo) = RoleTestContext.CreatePlayerMock(2, "BetPlayer", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("BetPlayer");
		betInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, betInfo.Object);

		WinnerContainer winners = new();
		winners.AddPlusWinner(betInfo.Object);

		// Act
		Totocalcio.SetBetTarget(1, 2);
		string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in winners);

		// Assert
		Assert.Contains("▲", tag);
		Assert.True(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void ModifiedWinPlayer_WhenBetTargetIsIgnoredRole_DoesNotAddWinner()
	{
		// Arrange
		Totocalcio role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new Totocalcio();

		var (_, betInfo) = RoleTestContext.CreatePlayerMock(2, "OtherToto", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("OtherToto");
		betInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, betInfo.Object);

		WinnerContainer winners = new();
		winners.AddPlusWinner(betInfo.Object);
		Totocalcio.SetBetTarget(1, 2);

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in winners);

		// Assert
		Assert.False(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}
}
