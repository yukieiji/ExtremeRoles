using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral.Yandere;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class YandereTests : IDisposable
{
	private static readonly FieldInfo blockTimerField = typeof(YandereRole)
		.GetField("blockTimer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo targetField = typeof(YandereRole)
		.GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;

	public YandereTests()
	{
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.SetupArrowTemplate();
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		this.context.TranslationMock
			.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns((string id, string def, Il2CppSystem.Object[] _) => id.Contains("Intro") || id.Contains("Important") ? "{0}" : (!string.IsNullOrEmpty(def) ? def : id));
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Yandere);
		YandereRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Yandere, role.Core.Id);
	}

	[Fact]
	public void SetOneSidedLover_UpdatesTagAndTryRolePlayerKillToAdjustsCoolTime()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		role.KillCoolTime = 20.0f;
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		var (target, _) = RoleTestContext.CreatePlayerMock(3, "Rival", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(lover.Object);
		PlayerCache.AddPlayerControl(target.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object, target.Object.Data);
		string emptyTag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Act
		YandereRole.SetOneSidedLover(1, 2);
		string loverTag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		string otherTag = role.GetRolePlayerNameTag(new SpecialCrew(), 3);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, lover.Object);
		float nonTargetCool = role.KillCoolTime;

		YandereRole.KillTarget kt = (YandereRole.KillTarget)targetField.GetValue(role)!;
		kt.Add(3);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, target.Object);
		float targetCool = role.KillCoolTime;

		// Assert
		Assert.Equal(string.Empty, emptyTag);
		Assert.Contains("♥", loverTag);
		Assert.Equal(string.Empty, otherTag);
		Assert.True(nonTargetCool > 20.0f);
		Assert.True(targetCool < nonTargetCool);
	}

	[Fact]
	public void Update_SharesOneSidedLoverAndRunsAwayWhenLoverDead()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", new Vector3(1f, 0f, 0f), true, false);
		PlayerCache.AddPlayerControl(lover.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object);
		role.IntroEndSetUp();
		role.OneSidedLover = lover.Object;
		blockTimerField.SetValue(role, 99.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.CanKill);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void Update_TracksNearbyPlayerIntoKillTarget_AndHookMurderRemovesIt()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", new Vector3(0f, 0f, 0f), false, false);
		var (rival, rivalInfo) = RoleTestContext.CreatePlayerMock(3, "Rival", new Vector3(0.2f, 0f, 0f), false, false);
		PlayerCache.AddPlayerControl(lover.Object);
		PlayerCache.AddPlayerControl(rival.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object, rivalInfo.Object);
		role.IntroEndSetUp();
		role.OneSidedLover = lover.Object;
		blockTimerField.SetValue(role, 99.0f);
		typeof(YandereRole).GetField("setTargetTime", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, 0.0f);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		YandereRole.KillTarget kt = (YandereRole.KillTarget)targetField.GetValue(role)!;
		bool added = kt.IsContain(3);
		bool canKillAfterAdd = role.CanKill;

		role.HookMurderPlayer(this.context.LocalPlayerMock.Object, rival.Object);
		bool removedAfterMurder = !kt.IsContain(3);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);
		role.HookRevive(rival.Object);

		// Assert
		Assert.True(added);
		Assert.True(canKillAfterAdd);
		Assert.True(removedAfterMurder);
	}

	[Fact]
	public void KillTarget_TracksAddedPlayersWithoutArrows_AndIsSameTeamWorks()
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		YandereRole.KillTarget target = new(false);
		YandereRole self = createInitializedYandere();
		self.SetControlId(1);
		YandereRole other = createInitializedYandere();
		other.SetControlId(2);

		// Act
		target.Add(2);
		bool containsAdded = target.IsContain(2);
		bool containsOther = target.IsContain(3);
		target.ArrowActivate(false);
		target.Remove(2);
		IntimateStatus intimate = new(true, 100, false);
		SurrogatorStatus surrogator = new(true, 100);

		// Assert
		Assert.True(containsAdded);
		Assert.False(containsOther);
		Assert.Equal(0, target.Count());
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
		Assert.NotNull(intimate);
		Assert.NotNull(surrogator);
	}

	[Fact]
	public void IntroBeginSetUp_AndDescriptions_AndDeadUpdate_WorkCorrectly()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		FieldInfo cacheField = typeof(PlayerCache).GetField("allPlayerControlCache", BindingFlags.NonPublic | BindingFlags.Static)!;
		var cacheList = (System.Collections.Generic.List<PlayerControl>)cacheField.GetValue(null)!;
		cacheList.Clear();
		cacheList.Add(p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		role.IntroBeginSetUp();
		string intro = role.GetIntroDescription();
		string important = role.GetImportantText();

		// Dead update hides arrows cleanly
		this.context.LocalPlayerInfoMock.SetupGet(i => i.IsDead).Returns(true);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Same(p2.Object, role.OneSidedLover);
		Assert.Contains("Beloved", intro);
		Assert.NotEmpty(important);
	}

	[Fact]
	public void Update_CoversBlockTimerRunawayAndMeetingEndRunawayBranches()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		var (other, otherInfo) = RoleTestContext.CreatePlayerMock(3, "Other", new Vector3(10f, 0f, 0f), false, false);
		PlayerCache.AddPlayerControl(lover.Object);
		PlayerCache.AddPlayerControl(other.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object, otherInfo.Object);
		role.IntroEndSetUp();
		role.OneSidedLover = lover.Object;

		// Act - blockTimer <= blockTargetTime increments blockTimer
		role.Update(this.context.LocalPlayerMock.Object);
		bool canKillWhileBlocked = role.CanKill;

		// Act - runaway timer hits limit -> next meeting end enables kill & runaway
		typeof(YandereRole).GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, 999.0f);
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();
		typeof(YandereRole).GetField("isRunawayNextMeetingEnd", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, true);
		role.ResetOnMeetingEnd(null);
		bool canKillAfterMeeting = role.CanKill;

		// Act - OneSidedLover == null after share runs away
		role.OneSidedLover = null;
		role.Update(this.context.LocalPlayerMock.Object);
		bool canKillWhenNull = role.CanKill;

		// Act - non-task phase returns early
		this.context.SetProgressState(GameProgressSystem.Progress.None);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(canKillWhileBlocked);
		Assert.True(canKillAfterMeeting);
		Assert.True(canKillWhenNull);
	}

	[Fact]
	public void KillTarget_WithArrows_UpdatesAndRemovesDeadPlayers()
	{
		// Arrange
		var (dead, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var (alive, _) = RoleTestContext.CreatePlayerMock(3, "Alive", new Vector3(1f, 2f, 0f), false, false);
		PlayerCache.AddPlayerControl(dead.Object);
		PlayerCache.AddPlayerControl(alive.Object);
		YandereRole.KillTarget kt = new(true);
		kt.Add(2);
		kt.Add(3);

		// Act
		kt.ArrowActivate(true);
		kt.Update();

		// Assert
		Assert.False(kt.IsContain(2));
		Assert.True(kt.IsContain(3));
	}

	private static YandereRole createInitializedYandere()
	{
		YandereRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
