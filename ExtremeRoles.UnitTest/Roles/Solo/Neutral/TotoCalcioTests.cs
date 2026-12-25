using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Resources;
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
		this.context.AddCachedSprite(ObjectPath.TotocalcioBetPlayer);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.TranslationMock
			.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns((string id, string def, Il2CppSystem.Object[] _) => id.Contains("FullDescription") ? "{0}" : (!string.IsNullOrEmpty(def) ? def : id));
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
	public void CreateAbility_IsAbilityUse_AndUseAbility_SetBetTargetAndSendRpc()
	{
		// Arrange
		Totocalcio role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		var (p2, betInfo) = RoleTestContext.CreatePlayerMock(2, "BetPlayer", new Vector3(0.2f, 0f, 0f), false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("BetPlayer");
		betInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, betInfo.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool canUseBefore = role.IsAbilityUse();
		bool used = role.UseAbility();
		bool canUseSameTarget = role.IsAbilityUse();

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(canUseBefore);
		Assert.True(used);
		Assert.False(canUseSameTarget);
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)2, this.context.WrittenBytes);
	}

	[Fact]
	public void UseAbility_WhenNoTarget_ReturnsFalse()
	{
		// Arrange
		Totocalcio role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();

		// Assert
		Assert.False(canUse);
		Assert.False(used);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenDeadPlayersExist_ScalesCoolTime()
	{
		// Arrange
		Totocalcio role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var gData = this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		gData.SetupGet(g => g.PlayerCount).Returns(2);
		float beforeCool = role.Button!.Behavior.CoolTime;

		// Act
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(role.Button.Behavior.CoolTime > beforeCool);
	}

	[Fact]
	public void SetBetTarget_UpdatesNameTagAndDescriptionAndModifiedWinPlayer()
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
		string emptyTag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		string loseDesc = role.GetFullDescription();

		// Act
		Totocalcio.SetBetTarget(1, 2);
		string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		string otherTag = role.GetRolePlayerNameTag(new SpecialCrew(), 3);
		string betDesc = role.GetFullDescription();
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in winners);

		// Assert
		Assert.Equal(string.Empty, emptyTag);
		Assert.Contains("loseNow", loseDesc);
		Assert.Contains("▲", tag);
		Assert.Equal(string.Empty, otherTag);
		Assert.Contains("BetPlayer", betDesc);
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
