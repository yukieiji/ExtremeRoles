using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SurvivorTests : IDisposable
{
	private readonly RoleTestContext context;

	public SurvivorTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Survivor);
		Survivor role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(70, role.Loader.GetValue<Survivor.SurvivorOption, int>(Survivor.SurvivorOption.AwakeTaskGage));
		Assert.Equal(100, role.Loader.GetValue<Survivor.SurvivorOption, int>(Survivor.SurvivorOption.DeadWinTaskGage));
		Assert.True(role.Loader.GetValue<Survivor.SurvivorOption, bool>(Survivor.SurvivorOption.NoWinSurvivorAssignGhostRole));
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsZero_AwakesAndKeepsOtherVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Survivor role = createInitializedSurvivor(0, 10, true, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.True(isAwake);
		Assert.True(role.HasOtherVision);
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsPositive_StaysAsleepAndDisablesOtherVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Survivor role = createInitializedSurvivor(7, 10, true, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.False(isAwake);
		Assert.False(role.HasOtherVision);
	}

	[Fact]
	public void IsAssignGhostRole_WhenNotDeadWinAndOptionDisabled_ReturnsFalse()
	{
		// Arrange
		Survivor role = createInitializedSurvivor(0, 10, false, false);

		// Act
		bool assignGhost = role.IsAssignGhostRole;

		// Assert
		Assert.False(assignGhost);
	}

	[Fact]
	public void IsAssignGhostRole_WhenOptionEnabled_ReturnsTrue()
	{
		// Arrange
		Survivor role = createInitializedSurvivor(0, 10, true, false);

		// Act
		bool assignGhost = role.IsAssignGhostRole;

		// Assert
		Assert.True(assignGhost);
	}

	[Fact]
	public void IsAssignGhostRole_WhenDeadWinAchieved_ReturnsTrue()
	{
		// Arrange
		Survivor role = createInitializedSurvivor(0, 10, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		Survivor.DeadWin(1);

		// Act
		bool assignGhost = role.IsAssignGhostRole;

		// Assert
		Assert.True(assignGhost);
	}

	[Fact]
	public void GetDisplayInfo_WhenAsleep_ReturnsCrewmateDisplay()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Survivor role = createInitializedSurvivor(7, 10, true, false);

		// Act
		string asleepName = role.GetColoredRoleName(false);
		string asleepFull = role.GetFullDescription();
		string asleepImp = role.GetImportantText(true);
		string asleepIntro = role.GetIntroDescription();
		Color asleepColor = role.GetNameColor(false);

		// Assert
		Assert.Contains("Crewmate", asleepName);
		Assert.Equal("CrewmateFullDescription", asleepFull);
		Assert.Contains("crewImportantText", asleepImp);
		Assert.Contains("CrewBlurb", asleepIntro);
		Assert.Equal(Palette.White, asleepColor);
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsSurvivorDisplay()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		Survivor role = createInitializedSurvivor(7, 10, true, false);

		// Act
		string awakeName = role.GetColoredRoleName(false);
		string awakeFull = role.GetFullDescription();
		string awakeImp = role.GetImportantText(true);
		string awakeIntro = role.GetIntroDescription();
		Color awakeColor = role.GetNameColor(false);

		// Assert
		Assert.Contains("Survivor", awakeName);
		Assert.Equal("SurvivorFullDescription", awakeFull);
		Assert.DoesNotContain("crewImportantText", awakeImp);
		Assert.Contains("SurvivorIntroDescription", awakeIntro);
		Assert.Equal(ColorPalette.SurvivorYellow, awakeColor);
	}

	[Fact]
	public void Update_WhenAliveAndTaskGageMeetsThresholds_SetsDeadWinAndAwakesWithRpcPayload()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Survivor role = createInitializedSurvivor(5, 0, false, true);
		ExtremeRoleManager.GameRole[1] = role;
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);
		Mock<Il2CppSystem.Collections.Generic.List<PlayerTask>> myTasksMock = RoleTestContext.CreateIl2CppListMock<PlayerTask>(
			new Mock<PlayerTask>(IntPtr.Zero).Object);
		Mock<PlayerControl>.Get(rolePlayer).SetupGet(p => p.myTasks).Returns(myTasksMock.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.True(role.IsAssignGhostRole);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal([(byte)1], this.context.WrittenBytes);
	}

	[Fact]
	public void ExiledAction_WhenNotDeadWin_DisablesHasTask()
	{
		// Arrange
		Survivor role = createInitializedSurvivor(0, 10, false, false);
		role.HasTask = true;

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.HasTask);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenDeadWinAlreadyAchieved_KeepsHasTask()
	{
		// Arrange
		Survivor role = createInitializedSurvivor(0, 10, false, false);
		role.HasTask = true;
		ExtremeRoleManager.GameRole[1] = role;
		Survivor.DeadWin(1);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.HasTask);
	}

	[Theory]
	[InlineData(GameOverReason.CrewmatesByTask, true)]
	[InlineData(GameOverReason.CrewmatesByVote, true)]
	[InlineData(GameOverReason.CrewmateDisconnect, true)]
	[InlineData(GameOverReason.HideAndSeek_CrewmatesByTimer, true)]
	[InlineData(GameOverReason.ImpostorsByKill, false)]
	public void ModifiedWinPlayer_WhenDeadAndNotDeadWin_RemovesOnCrewmateWinReasons(
		GameOverReason reason,
		bool shouldRemove)
	{
		// Arrange
		Survivor role = createInitializedSurvivor(0, 10, false, false);
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(1, "Survivor", Vector3.zero, true, false);
		WinnerContainer winners = new();
		winners.AddPlusWinner(deadInfo.Object);

		// Act
		role.ModifiedWinPlayer(deadInfo.Object, reason, in winners);

		// Assert
		Assert.Equal(!shouldRemove, winners.Contains(deadInfo.Object.PlayerName));
	}

	[Fact]
	public void ModifiedWinPlayer_WhenDeadWinAchieved_KeepsWinner()
	{
		// Arrange
		Survivor role = createInitializedSurvivor(0, 10, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		Survivor.DeadWin(1);
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(1, "Survivor", Vector3.zero, true, false);
		WinnerContainer winners = new();
		winners.AddPlusWinner(deadInfo.Object);

		// Act
		role.ModifiedWinPlayer(deadInfo.Object, GameOverReason.CrewmatesByTask, in winners);

		// Assert
		Assert.True(winners.Contains(deadInfo.Object.PlayerName));
	}

	private Survivor createInitializedSurvivor(
		int awakeTaskGageSelection,
		int deadWinTaskGageSelection,
		bool noWinAssignGhostRole,
		bool hasOtherVision)
	{
		Survivor role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Survivor.SurvivorOption.AwakeTaskGage, awakeTaskGageSelection);
		this.context.SetOptionSelection(role.Loader, Survivor.SurvivorOption.DeadWinTaskGage, deadWinTaskGageSelection);
		this.context.SetOptionSelection(role.Loader, Survivor.SurvivorOption.NoWinSurvivorAssignGhostRole, noWinAssignGhostRole ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, hasOtherVision ? 1 : 0);
		role.Initialize();
		return role;
	}
}
