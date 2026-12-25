using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LeaderTests : IDisposable
{
	private readonly RoleTestContext context;

	public LeaderTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GetRoleTag_AndVisual_FormatCurrentAndWinMoney()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		LiberalMoneyBankSystem bank = createBank(option);
		LeaderVisual visual = new(bank);
		Leader role = createLeader(option, bank, visual);

		// Act
		string tag = role.GetRoleTag();
		string looked = visual.GetLookedToThisTag(1);

		// Assert
		Assert.Contains($"0/{bank.WinMoney}", tag);
		Assert.Equal(tag, looked);
		Assert.Equal(114514, role.Order);
	}

	[Fact]
	public void LeaderStatus_OtherLiberal_CountsOnlyAliveConnectedNonLeaderLiberals()
	{
		// Arrange
		var (_, aliveLiberal) = RoleTestContext.CreatePlayerMock(2, "Dove", Vector3.zero, false, false);
		var (_, deadLiberal) = RoleTestContext.CreatePlayerMock(3, "Dead", Vector3.zero, true, false);
		var (_, crew) = RoleTestContext.CreatePlayerMock(4, "Crew", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, aliveLiberal.Object, deadLiberal.Object, crew.Object);
		ExtremeRoleManager.GameRole[1] = createLeader(getLiberalOption(), createBank(getLiberalOption()), null);
		ExtremeRoleManager.GameRole[2] = new SpecialDove();
		ExtremeRoleManager.GameRole[3] = new SpecialMilitant();
		ExtremeRoleManager.GameRole[4] = new SpecialCrew();
		LeaderStatus status = new();

		// Act
		int count = status.OtherLiberal;

		// Assert
		Assert.Equal(1, count);
	}

	[Fact]
	public void LeaderAbilityHandler_RespectsCanKilledAndOtherLiberalCount()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledLeader, 0);
		LeaderCoreOption coreOption = new(option);
		LeaderStatus status = new();
		LeaderAbilityHandler handler = new(coreOption, status);
		var (_, aliveLiberal) = RoleTestContext.CreatePlayerMock(2, "Dove", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, aliveLiberal.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialDove();
		Mock<GameObject> chatGo = new(IntPtr.Zero);
		chatGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<ChatController> chat = new(IntPtr.Zero);
		chat.SetupGet(c => c.gameObject).Returns(chatGo.Object);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);

		// Act
		bool blockedWithOther = handler.IsBlockKillFrom(3);
		bool validKill = handler.IsValidKillFromSource(3);
		bool validAbility = handler.IsValidAbilitySource(3);

		// Assert
		Assert.True(blockedWithOther);
		Assert.False(validKill);
		Assert.False(validAbility);
	}

	[Fact]
	public void ModifiedVote_AndGetModdedVoteInfo_CancelVotesWhenInvincible()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledLeader, 0);
		Leader role = createLeader(option, createBank(option), null);
		var (_, aliveLiberal) = RoleTestContext.CreatePlayerMock(2, "Dove", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, aliveLiberal.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialDove();
		Mock<GameObject> chatGo = new(IntPtr.Zero);
		chatGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<ChatController> chat = new(IntPtr.Zero);
		chat.SetupGet(c => c.gameObject).Returns(chatGo.Object);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);

		Dictionary<byte, byte> voteTarget = new() { [2] = 1, [3] = 2 };
		Dictionary<byte, int> voteResult = new() { [1] = 2, [2] = 1 };
		VoteInfoCollector collector = new();
		collector.AddTo(2, 1);
		collector.AddTo(2, 1);
		collector.AddTo(3, 2);

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);
		List<VoteInfo> modded = role.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object).ToList();
		role.ResetModifier();

		// Assert
		Assert.False(voteResult.ContainsKey(1));
		Assert.Equal(1, voteResult[2]);
		Assert.Single(modded);
		Assert.Equal((byte)1, modded[0].TargetId);
		Assert.Equal(-2, modded[0].Count);
	}

	[Fact]
	public void GetRolePlayerNameTag_ShowsOwnTagAndLiberalPartnerTags()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		Leader role = createLeader(option, createBank(option), null);
		SpecialMilitant sm = new();
		SpecialCrew crew = new();

		// Act
		string selfTag = role.GetRolePlayerNameTag(role, 1);
		string crewTag = role.GetRolePlayerNameTag(crew, 3);
		string smTag = role.GetRolePlayerNameTag(sm, 2);

		// Assert
		Assert.Equal(role.GetRoleTag(), selfTag);
		Assert.Equal(string.Empty, crewTag);
		Assert.Contains("Sm", smTag);
	}

	[Fact]
	public void HookMurderPlayer_AddsMoneyOnlyForLiberalKillers()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		LiberalMoneyBankSystem bank = createBank(option);
		Leader role = createLeader(option, bank, null);
		SpecialMilitant sm = new();
		sm.CreateRoleAllOption();
		this.context.SetOptionSelection(sm.Loader, SpecialMilitant.SpecialMilitantOption.KillMoney, 14);
		sm.Initialize();
		ExtremeRoleManager.GameRole[2] = sm;
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		var (smPlayer, _) = RoleTestContext.CreatePlayerMock(2, "SM", Vector3.zero, false, false);
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(3, "Crew", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(4, "Victim", Vector3.zero, true, false);
		this.context.ResetRpcBuffers();

		// Act
		role.HookMurderPlayer(crewPlayer.Object, victim.Object);
		int afterCrewKill = this.context.LastSentSystemBytes.Count;
		role.HookMurderPlayer(smPlayer.Object, victim.Object);
		int afterSmKill = this.context.LastSentSystemBytes.Count;

		// Assert
		Assert.Equal(0, afterCrewKill);
		Assert.True(afterSmKill > 0);
	}

	[Fact]
	public void Update_WhenGameNotStarted_ResetsReviver_AndIsBlockShowInfoReturnsFalse()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		Leader role = createLeader(option, createBank(option), null);
		this.context.SetProgressState(GameProgressSystem.Progress.IntroStart);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		bool meetingBlocked = role.IsBlockShowMeetingRoleInfo();
		bool playingBlocked = role.IsBlockShowPlayingRoleInfo();
		role.ExiledAction(this.context.LocalPlayerMock.Object);
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(meetingBlocked);
		Assert.False(playingBlocked);
	}

	[Fact]
	public void Constructor_WithKillVisionAndRangeOverrides_AppliesLeaderSettings()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKillLeader, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderHasOtherVisonSize, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderHasOtherKillRange, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderHasOtherKillCool, 1);
		LiberalMoneyBankSystem bank = createBank(option);
		LeaderVisual visual = new(bank);
		LeaderCoreOption core = new(option);
		LeaderStatus status = new();

		// Act
		Leader role = new(visual, core, option, status);

		// Assert
		Assert.True(role.HasOtherVision);
		Assert.True(role.HasOtherKillRange);
		Assert.True(role.HasOtherKillCool);
	}

	[Fact]
	public void Update_WhenGameNowAndAutoExitWithNoOtherLiberal_SendsSelfKillRpc()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		LiberalMoneyBankSystem bank = createBank(option);
		LeaderVisual visual = new(bank);
		LeaderCoreOption core = new(option);
		typeof(LeaderCoreOption)
			.GetField("<IsAutoExit>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(core, true);
		LeaderStatus status = new();
		Leader role = new(visual, core, option, status);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)1, this.context.WrittenBytes);
	}

	[Fact]
	public void ExiledAction_WhenAutoReviveAndOtherLiberalAlive_StartsReviver()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		LiberalMoneyBankSystem bank = createBank(option);
		LeaderVisual visual = new(bank);
		LeaderCoreOption core = new(option);
		typeof(LeaderCoreOption)
			.GetField("<IsAutoRevive>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(core, true);
		LeaderStatus status = new();
		Leader role = new(visual, core, option, status);
		var (_, aliveLiberal) = RoleTestContext.CreatePlayerMock(2, "Dove", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, aliveLiberal.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialDove();
		Mock<GameObject> chatGo = new(IntPtr.Zero);
		chatGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<ChatController> chat = new(IntPtr.Zero);
		chat.SetupGet(c => c.gameObject).Returns(chatGo.Object);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);
		bool revivingMeeting = role.IsBlockShowMeetingRoleInfo();
		bool revivingPlaying = role.IsBlockShowPlayingRoleInfo();

		// Assert
		Assert.True(revivingMeeting);
		Assert.True(revivingPlaying);
	}

	private static LiberalDefaultOptionLoader getLiberalOption()
	{
		return ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
	}

	private static LiberalMoneyBankSystem createBank(LiberalDefaultOptionLoader option)
	{
		return ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
	}

	private static Leader createLeader(LiberalDefaultOptionLoader option, LiberalMoneyBankSystem bank, LeaderVisual? visual)
	{
		LeaderVisual v = visual ?? new LeaderVisual(bank);
		LeaderCoreOption core = new(option);
		LeaderStatus status = new();
		Leader role = new(v, core, option, status);
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
