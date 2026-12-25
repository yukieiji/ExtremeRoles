using System;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Combination.HeroAcademia;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;
using ExtremeRoles.Roles.Solo.Neutral.Yoko;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TotoCalcioTests : IDisposable
{
	private readonly RoleTestContext context;

	public TotoCalcioTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.TotocalcioBetPlayer);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.TranslationMock
				.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
				.Returns((string id, string def, Il2CppSystem.Object[] _) => id.Contains("FullDescription") ? "{0}" : (!string.IsNullOrEmpty(def) ? def : id));
		}
		catch
		{
			Dispose();
			throw;
		}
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
	public void IsAbilityUse_WhenTargetInRangeAndNotBet_ReturnsTrue()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		setupBetTargetPlayer(2, "BetPlayer", new Vector3(0.2f, 0f, 0f), new SpecialCrew());

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_SendsSetBetTargetRpcAndSetsBetTarget()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		ExtremeRoleManager.GameRole[1] = role;
		setupBetTargetPlayer(2, "BetPlayer", new Vector3(0.2f, 0f, 0f), new SpecialCrew());
		role.IsAbilityUse();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.TotocalcioSetBetPlayer,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1, (byte)2], this.context.WrittenBytes);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetMatchesCurrentBet_ReturnsFalse()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		ExtremeRoleManager.GameRole[1] = role;
		setupBetTargetPlayer(2, "BetPlayer", new Vector3(0.2f, 0f, 0f), new SpecialCrew());
		Totocalcio.SetBetTarget(1, 2);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenNoTarget_ReturnsFalse()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_WhenNoTarget_ReturnsFalse()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenDeadPlayersExist_ScalesCoolTime()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		role.CreateAbility();
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var gData = this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		gData.SetupGet(g => g.PlayerCount).Returns(2);
		float beforeCool = role.Button!.Behavior.CoolTime;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.True(role.Button.Behavior.CoolTime > beforeCool);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenNoDeadPlayers_DoesNotChangeCoolTime()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		role.CreateAbility();
		var (_, aliveInfo) = RoleTestContext.CreatePlayerMock(2, "Alive", Vector3.zero, false, false);
		var gData = this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, aliveInfo.Object);
		gData.SetupGet(g => g.PlayerCount).Returns(2);
		float beforeCool = role.Button!.Behavior.CoolTime;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(beforeCool, role.Button.Behavior.CoolTime);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenButtonIsNull_ReturnsBeforeReadingGameData()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var gData = this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		gData.VerifyGet(g => g.AllPlayers, Times.Never);
	}

	[Fact]
	public void GetRolePlayerNameTag_WhenBetPlayerNull_ReturnsEmpty()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();

		// Act
		string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.Equal(string.Empty, tag);
	}

	[Fact]
	public void GetFullDescription_WhenBetPlayerNull_ContainsLoseNow()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Contains("loseNow", description);
	}

	[Fact]
	public void SetBetTarget_UpdatesRolePlayerNameTagForBetTarget()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		ExtremeRoleManager.GameRole[1] = role;
		setupBetTargetPlayer(2, "BetPlayer", Vector3.zero, new SpecialCrew());

		// Act
		Totocalcio.SetBetTarget(1, 2);

		// Assert
		string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		string otherTag = role.GetRolePlayerNameTag(new SpecialCrew(), 3);
		Assert.Contains("▲", tag);
		Assert.Equal(string.Empty, otherTag);
	}

	[Fact]
	public void GetFullDescription_WhenBetPlayerSet_ContainsBetPlayerName()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		ExtremeRoleManager.GameRole[1] = role;
		setupBetTargetPlayer(2, "BetPlayer", Vector3.zero, new SpecialCrew());
		Totocalcio.SetBetTarget(1, 2);

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Contains("BetPlayer", description);
	}

	[Fact]
	public void ModifiedWinPlayer_WhenBetTargetWins_AddsTotocalcio()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		ExtremeRoleManager.GameRole[1] = role;
		var betInfo = setupBetTargetPlayer(2, "BetPlayer", Vector3.zero, new SpecialCrew());
		Totocalcio.SetBetTarget(1, 2);
		WinnerContainer winners = new();
		winners.AddPlusWinner(betInfo.Object);

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in winners);

		// Assert
		Assert.True(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void ModifiedWinPlayer_WhenBetPlayerNull_DoesNotAddWinner()
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		WinnerContainer winners = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in winners);

		// Assert
		Assert.False(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Theory]
	[InlineData(ExtremeRoleId.Totocalcio)]
	[InlineData(ExtremeRoleId.Yoko)]
	[InlineData(ExtremeRoleId.Vigilante)]
	public void ModifiedWinPlayer_WhenBetTargetIsIgnoredRole_DoesNotAddWinner(ExtremeRoleId ignoredRoleId)
	{
		// Arrange
		Totocalcio role = createInitializedTotocalcio();
		ExtremeRoleManager.GameRole[1] = role;
		SingleRoleBase ignoredRole = ignoredRoleId switch
		{
			ExtremeRoleId.Yoko => new YokoRole(),
			ExtremeRoleId.Vigilante => new Vigilante(),
			_ => new Totocalcio(),
		};
		var betInfo = setupBetTargetPlayer(2, "IgnoredTarget", Vector3.zero, ignoredRole);
		Totocalcio.SetBetTarget(1, 2);
		WinnerContainer winners = new();
		winners.AddPlusWinner(betInfo.Object);

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in winners);

		// Assert
		Assert.False(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	private static Totocalcio createInitializedTotocalcio()
	{
		Totocalcio role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}

	private Mock<NetworkedPlayerInfo> setupBetTargetPlayer(
		byte playerId,
		string playerName,
		Vector3 position,
		SingleRoleBase targetRole)
	{
		ExtremeRoleManager.GameRole[playerId] = targetRole;
		var (_, betInfo) = RoleTestContext.CreatePlayerMock(playerId, playerName, position, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns(playerName);
		betInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, betInfo.Object);
		return betInfo;
	}
}
