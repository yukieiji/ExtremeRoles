using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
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
	public void LeaderAbilityHandler_WhenCannotBeKilled_BlocksKillAndAbilityTarget()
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
	public void LeaderAbilityHandler_WhenCanBeKilled_AllowsKillButBlocksAbilityTarget()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledLeader, 1);
		LeaderCoreOption coreOption = new(option);
		LeaderStatus status = new();
		LeaderAbilityHandler handler = new(coreOption, status);

		// Act
		bool blocked = handler.IsBlockKillFrom(3);
		bool validKill = handler.IsValidKillFromSource(3);
		bool validAbility = handler.IsValidAbilitySource(3);

		// Assert
		Assert.False(blocked);
		Assert.True(validKill);
		Assert.False(validAbility);
	}

	[Fact]
	public void ModifiedVote_CancelsVotesWhenInvincible()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledLeader, 0);
		Leader role = createLeader(option, createBank(option), null);
		var (_, aliveLiberal) = RoleTestContext.CreatePlayerMock(2, "Dove", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, aliveLiberal.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialDove();

		Dictionary<byte, byte> voteTarget = new() { [2] = 1, [3] = 2 };
		Dictionary<byte, int> voteResult = new() { [1] = 2, [2] = 1 };

		// Act
		role.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.False(voteResult.ContainsKey(1));
		Assert.Equal(1, voteResult[2]);
	}

	[Fact]
	public void GetModdedVoteInfo_ReturnsNegativeCountForSelfVotesWhenInvincible()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledLeader, 0);
		Leader role = createLeader(option, createBank(option), null);
		var (_, aliveLiberal) = RoleTestContext.CreatePlayerMock(2, "Dove", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, aliveLiberal.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialDove();

		VoteInfoCollector collector = new();
		collector.AddTo(2, 1);
		collector.AddTo(2, 1);
		collector.AddTo(3, 2);

		// Act
		List<VoteInfo> modded = role.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object).ToList();

		// Assert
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
	public void HookMurderPlayer_WhenCrewKills_DoesNotSendMoneyRpc()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		LiberalMoneyBankSystem bank = createBank(option);
		Leader role = createLeader(option, bank, null);
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(3, "Crew", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(4, "Victim", Vector3.zero, true, false);
		this.context.ResetRpcBuffers();

		// Act
		role.HookMurderPlayer(crewPlayer.Object, victim.Object);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.Empty(this.context.LastSentSystemBytes);
	}

	[Fact]
	public void HookMurderPlayer_WhenSpecialMilitantKills_SendsKillMoneyRpc()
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
		var (smPlayer, _) = RoleTestContext.CreatePlayerMock(2, "SM", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(4, "Victim", Vector3.zero, true, false);
		this.context.ResetRpcBuffers();

		// Act
		role.HookMurderPlayer(smPlayer.Object, victim.Object);

		// Assert
		Assert.Equal(15.0f, bank.Money, 3);
		Assert.Equal((byte)LiberalMoneyBankSystem.SystemType, this.context.LastSentSystemBytes[0]);
		Assert.Equal((byte)LiberalMoneyBankSystem.Ops.Add, this.context.LastSentSystemBytes[1]);
		Assert.Equal((byte)2, this.context.LastSentSystemBytes[2]);
		Assert.Equal((byte)LiberalMoneyHistory.Reason.AddOnKill, this.context.LastSentSystemBytes[3]);
	}

	[Fact]
	public void Update_WhenGameNotStarted_ResetsActiveReviver()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		Leader role = createLeader(option, createBank(option), null);
		LeaderStatus status = Assert.IsType<LeaderStatus>(role.Status);
		setupHudChat();
		status.Reviver.Start(this.context.LocalPlayerMock.Object);
		Mock<GameObject> resurrectTextGo = Mock.Get(this.context.KillButtonMock.Object.cooldownTimerText.gameObject);
		resurrectTextGo.Invocations.Clear();
		this.context.SetProgressState(GameProgressSystem.Progress.IntroStart);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsBlockShowMeetingRoleInfo());
		Assert.True(role.IsBlockShowPlayingRoleInfo());
		resurrectTextGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void Constructor_WithKillVisionAndRangeOverrides_AppliesLeaderSettings()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKillLeader, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderHasOtherVisonSize, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderVison, 10);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderHasOtherKillRange, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderKillRange, 2);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderHasOtherKillCool, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LeaderKillCool, 10);
		float expectedVision = option.GetValue<LiberalGlobalSetting, float>(LiberalGlobalSetting.LeaderVison);
		int expectedKillRange = option.GetValue<LiberalGlobalSetting, int>(LiberalGlobalSetting.LeaderKillRange);
		float expectedKillCool = option.GetValue<LiberalGlobalSetting, float>(LiberalGlobalSetting.LeaderKillCool);
		LiberalMoneyBankSystem bank = createBank(option);
		LeaderVisual visual = new(bank);
		LeaderCoreOption core = new(option);
		LeaderStatus status = new();

		// Act
		Leader role = new(visual, core, option, status);

		// Assert
		Assert.True(role.HasOtherVision);
		Assert.Equal(expectedVision, role.Vision, 3);
		Assert.True(role.HasOtherKillRange);
		Assert.Equal(expectedKillRange, role.KillRange);
		Assert.True(role.HasOtherKillCool);
		Assert.Equal(expectedKillCool, role.KillCoolTime, 3);
	}

	[Fact]
	public void Update_WhenGameNowAndAutoExitWithNoOtherLiberal_SendsSelfKillRpc()
	{
		// Arrange
		bool hasSpawnCategory = OptionManager.Instance.TryGetCategory(
			OptionTab.GeneralTab, (int)SpawnOptionCategory.RoleSpawnCategory, out var spawnCategory);
		Assert.True(hasSpawnCategory);
		Assert.NotNull(spawnCategory);
		Assert.True(spawnCategory.TryGet(RoleSpawnOption.MaxLiberal, out var maxLiberalOption));
		int prevMaxLiberal = maxLiberalOption!.Selection;
		maxLiberalOption.Selection = 2;
		try
		{
			LiberalDefaultOptionLoader option = getLiberalOption();
			this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledLeader, 0);
			this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledWhenLeaderSolo, 0);
			this.context.SetOptionSelection(option, LiberalGlobalSetting.IsAutoExitWhenLeaderSolo, 1);
			LiberalMoneyBankSystem bank = createBank(option);
			LeaderVisual visual = new(bank);
			LeaderCoreOption core = new(option);
			LeaderStatus status = new();
			Leader role = new(visual, core, option, status);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
			this.context.ResetRpcBuffers();

			// Act
			role.Update(this.context.LocalPlayerMock.Object);

			// Assert
			Assert.True(core.IsAutoExit);
			Assert.Equal(1, this.context.StartRpcCallCount);
			Assert.Equal((byte)1, this.context.WrittenBytes[0]);
			Assert.Equal((byte)1, this.context.WrittenBytes[1]);
			Assert.Equal((byte)0, this.context.WrittenBytes[2]);
			this.context.ClientMock.Verify(
				c => c.StartRpcImmediately(
					It.IsAny<uint>(),
					(byte)RPCOperator.Command.UncheckedMurderPlayer,
					It.IsAny<Hazel.SendOption>(),
					It.IsAny<int>()),
				Times.Once);
		}
		finally
		{
			maxLiberalOption.Selection = prevMaxLiberal;
		}
	}

	[Fact]
	public void ExiledAction_WhenAutoReviveAndOtherLiberalAlive_StartsReviver()
	{
		// Arrange
		bool hasSpawnCategory = OptionManager.Instance.TryGetCategory(
			OptionTab.GeneralTab, (int)SpawnOptionCategory.RoleSpawnCategory, out var spawnCategory);
		Assert.True(hasSpawnCategory);
		Assert.NotNull(spawnCategory);
		Assert.True(spawnCategory.TryGet(RoleSpawnOption.MaxLiberal, out var maxLiberalOption));
		int prevMaxLiberal = maxLiberalOption!.Selection;
		maxLiberalOption.Selection = 2;
		try
		{
			LiberalDefaultOptionLoader option = getLiberalOption();
			this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledLeader, 0);
			this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledWhenLeaderSolo, 1);
			this.context.SetOptionSelection(option, LiberalGlobalSetting.IsAutoRevive, 1);
			LiberalMoneyBankSystem bank = createBank(option);
			LeaderVisual visual = new(bank);
			LeaderCoreOption core = new(option);
			LeaderStatus status = new();
			Leader role = new(visual, core, option, status);
			var (_, aliveLiberal) = RoleTestContext.CreatePlayerMock(2, "Dove", Vector3.zero, false, false);
			this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, aliveLiberal.Object);
			ExtremeRoleManager.GameRole[2] = new SpecialDove();
			setupHudChat();
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			role.Update(this.context.LocalPlayerMock.Object);

			// Act
			role.ExiledAction(this.context.LocalPlayerMock.Object);

			// Assert
			Assert.True(core.IsAutoRevive);
			Assert.True(role.IsBlockShowMeetingRoleInfo());
			Assert.True(role.IsBlockShowPlayingRoleInfo());
		}
		finally
		{
			maxLiberalOption.Selection = prevMaxLiberal;
		}
	}

	private void setupHudChat()
	{
		Mock<GameObject> chatGo = new(IntPtr.Zero);
		chatGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<ChatController> chat = new(IntPtr.Zero);
		chat.SetupGet(c => c.gameObject).Returns(chatGo.Object);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);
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
