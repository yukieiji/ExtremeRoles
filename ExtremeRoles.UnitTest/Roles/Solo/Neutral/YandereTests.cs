using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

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

	private static readonly FieldInfo setTargetTimeField = typeof(YandereRole)
		.GetField("setTargetTime", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo timerField = typeof(YandereRole)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo targetField = typeof(YandereRole)
		.GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo progressField = typeof(YandereRole)
		.GetField("progress", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo allPlayerControlCacheField = typeof(PlayerCache)
		.GetField("allPlayerControlCache", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly RoleTestContext context;

	public YandereTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.SetupArrowTemplate();
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			this.context.TranslationMock
				.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
				.Returns((string id, string def, Il2CppSystem.Object[] _) => id.Contains("Intro") || id.Contains("Important") ? "{0}" : (!string.IsNullOrEmpty(def) ? def : id));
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
	public void GetRolePlayerNameTag_WhenOneSidedLoverNull_ReturnsEmpty()
	{
		// Arrange
		YandereRole role = createInitializedYandere();

		// Act
		string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.Equal(string.Empty, tag);
	}

	[Fact]
	public void SetOneSidedLover_SetsHeartTagOnlyForLover()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(lover.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object);

		// Act
		YandereRole.SetOneSidedLover(1, 2);

		// Assert
		string loverTag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		string otherTag = role.GetRolePlayerNameTag(new SpecialCrew(), 3);
		Assert.Contains("♥", loverTag);
		Assert.Equal(string.Empty, otherTag);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetNotTracked_MultipliesKillCoolTime()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		role.KillCoolTime = 20.0f;
		var (lover, _) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, lover.Object);

		// Assert
		Assert.True(role.KillCoolTime > 20.0f);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetTracked_ReducesKillCoolTime()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		role.KillCoolTime = 20.0f;
		var (target, _) = RoleTestContext.CreatePlayerMock(3, "Rival", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(target.Object);
		YandereRole.KillTarget kt = (YandereRole.KillTarget)targetField.GetValue(role)!;
		kt.Add(3);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, target.Object);

		// Assert
		Assert.True(role.KillCoolTime < 20.0f);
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
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.CanKill);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.YandereSetOneSidedLover,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1, (byte)2], this.context.WrittenBytes);
	}

	[Fact]
	public void Update_WhenNearbyPlayerReachesSetTargetTime_AddsKillTargetAndEnablesKill()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		var (rival, rivalInfo) = RoleTestContext.CreatePlayerMock(3, "Rival", new Vector3(0.2f, 0f, 0f), false, false);
		PlayerCache.AddPlayerControl(lover.Object);
		PlayerCache.AddPlayerControl(rival.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object, rivalInfo.Object);
		role.IntroEndSetUp();
		role.OneSidedLover = lover.Object;
		blockTimerField.SetValue(role, 99.0f);
		setTargetTimeField.SetValue(role, 0.0f);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		YandereRole.KillTarget kt = (YandereRole.KillTarget)targetField.GetValue(role)!;
		Assert.True(kt.IsContain(3));
		Assert.True(role.CanKill);
	}

	[Fact]
	public void HookMurderPlayer_RemovesKilledTargetFromKillTarget()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		var (rival, _) = RoleTestContext.CreatePlayerMock(3, "Rival", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(rival.Object);
		YandereRole.KillTarget kt = (YandereRole.KillTarget)targetField.GetValue(role)!;
		kt.Add(3);

		// Act
		role.HookMurderPlayer(this.context.LocalPlayerMock.Object, rival.Object);

		// Assert
		Assert.False(kt.IsContain(3));
	}

	[Fact]
	public void HookRevive_AddsRevivedPlayerBackIntoProgress()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		var (rival, _) = RoleTestContext.CreatePlayerMock(3, "Rival", Vector3.zero, false, false);

		// Act
		role.HookRevive(rival.Object);

		// Assert
		Dictionary<byte, float> progress = (Dictionary<byte, float>)progressField.GetValue(role)!;
		Assert.True(progress.ContainsKey(3));
	}

	[Fact]
	public void KillTarget_Add_TracksAddedPlayer()
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		YandereRole.KillTarget target = new(false);

		// Act
		target.Add(2);

		// Assert
		Assert.True(target.IsContain(2));
		Assert.False(target.IsContain(3));
		Assert.Equal(1, target.Count());
	}

	[Fact]
	public void KillTarget_Remove_DeletesTrackedPlayer()
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		YandereRole.KillTarget target = new(false);
		target.Add(2);

		// Act
		target.Remove(2);

		// Assert
		Assert.Equal(0, target.Count());
		Assert.False(target.IsContain(2));
	}

	[Fact]
	public void KillTarget_WithArrows_RemovesDeadPlayersOnUpdate()
	{
		// Arrange
		var (dead, _) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var (alive, _) = RoleTestContext.CreatePlayerMock(3, "Alive", new Vector3(1f, 2f, 0f), false, false);
		PlayerCache.AddPlayerControl(dead.Object);
		PlayerCache.AddPlayerControl(alive.Object);
		YandereRole.KillTarget kt = new(true);
		kt.Add(2);
		kt.Add(3);

		// Act
		kt.Update();

		// Assert
		Assert.False(kt.IsContain(2));
		Assert.True(kt.IsContain(3));
	}

	[Fact]
	public void IsSameTeam_WithSameControlId_ReturnsTrue()
	{
		// Arrange
		YandereRole self = createInitializedYandere();
		self.SetControlId(1);

		// Act
		bool sameTeam = self.IsSameTeam(self);

		// Assert
		Assert.True(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithDifferentControlId_ReturnsFalse()
	{
		// Arrange
		YandereRole self = createInitializedYandere();
		self.SetControlId(1);
		YandereRole other = createInitializedYandere();
		other.SetControlId(2);

		// Act
		bool sameTeam = self.IsSameTeam(other);

		// Assert
		Assert.False(sameTeam);
	}

	[Fact]
	public void IntroBeginSetUp_SelectsValidOneSidedLoverAndFormatsDescriptions()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		List<PlayerControl> cacheList = (List<PlayerControl>)allPlayerControlCacheField.GetValue(null)!;
		cacheList.Clear();
		cacheList.Add(p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		role.IntroBeginSetUp();

		// Assert
		Assert.Same(p2.Object, role.OneSidedLover);
		Assert.Contains("Beloved", role.GetIntroDescription());
		Assert.NotEmpty(role.GetImportantText());
	}

	[Fact]
	public void Update_WhileBlockTimerBelowThreshold_KeepsCanKillFalse()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(lover.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object);
		role.IntroEndSetUp();
		role.OneSidedLover = lover.Object;

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.CanKill);
	}

	[Fact]
	public void Update_WhenTimerReachesLimit_NextMeetingEndEnablesRunawayKill()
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
		timerField.SetValue(role, 999.0f);
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(role.CanKill);
	}

	[Fact]
	public void Update_WhenOneSidedLoverBecomesNullAfterShare_EnablesRunawayKill()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(lover.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object);
		role.IntroEndSetUp();
		role.OneSidedLover = lover.Object;
		role.Update(this.context.LocalPlayerMock.Object);
		role.OneSidedLover = null;

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.CanKill);
	}

	[Fact]
	public void Update_WhenOutsideTaskPhase_DoesNotEnableKill()
	{
		// Arrange
		YandereRole role = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = role;
		var (lover, loverInfo) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, true, false);
		PlayerCache.AddPlayerControl(lover.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, loverInfo.Object);
		role.IntroEndSetUp();
		role.OneSidedLover = lover.Object;
		blockTimerField.SetValue(role, 99.0f);
		this.context.SetProgressState(GameProgressSystem.Progress.None);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.CanKill);
	}

	[Fact]
	public void IntimateStatus_Update_TracksOneSidedLoverAndSetsSeeYandere()
	{
		// Arrange
		YandereRole yandere = createInitializedYandere();
		ExtremeRoleManager.GameRole[1] = yandere;
		var (lover, _) = RoleTestContext.CreatePlayerMock(2, "Beloved", Vector3.zero, false, false);
		SpecialCrew loverRole = new();
		ExtremeRoleManager.GameRole[2] = loverRole;
		yandere.OneSidedLover = lover.Object;
		PlayerControl intimatePlayer = RoleTestContext.CreatePlayerWithTasks(3, 1, 2, false, false);
		IntimateStatus status = new(true, 50, false);

		// Act
		status.Update(intimatePlayer);

		// Assert
		Assert.True(status.SeeYandere);
		Assert.True(status.IsOneSideLover(loverRole));
	}

	[Fact]
	public void SurrogatorStatus_Update_WhenTaskGageMeetsThreshold_SetsSeeYandereTrue()
	{
		// Arrange
		PlayerControl surrogatorPlayer = RoleTestContext.CreatePlayerWithTasks(3, 1, 2, false, false);
		SurrogatorStatus status = new(true, 50);

		// Act
		status.Update(surrogatorPlayer);

		// Assert
		Assert.True(status.SeeYandere);
	}

	[Fact]
	public void SurrogatorStatus_Update_WhenTaskGageBelowThreshold_KeepsSeeYandereFalse()
	{
		// Arrange
		PlayerControl surrogatorPlayer = RoleTestContext.CreatePlayerWithTasks(3, 1, 4, false, false);
		SurrogatorStatus status = new(true, 50);

		// Act
		status.Update(surrogatorPlayer);

		// Assert
		Assert.False(status.SeeYandere);
	}

	private static YandereRole createInitializedYandere()
	{
		YandereRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
