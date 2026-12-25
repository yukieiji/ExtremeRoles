using System;

using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.SystemType.OnemanMeetingSystem;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Liberal;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AvalonTests : IDisposable
{
	private readonly RoleTestContext context;

	public AvalonTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void AvalonRole_CreateOption_ContainsAssassinAndMarlin()
	{
		// Arrange
		AvalonRole manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Assassin);
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Marlin);
	}

	[Fact]
	public void AssassinAbilityHandler_WhenCannotBeKilled_BlocksAllSources()
	{
		// Arrange
		AssassinStatusModel status = new(false, false, false, false, false);
		AssassinAbilityHandler handler = new(status);

		// Act
		bool blockNull = handler.IsBlockKillFrom(null);
		bool blockCrew = handler.IsBlockKillFrom(2);

		// Assert
		Assert.True(blockNull);
		Assert.True(blockCrew);
		Assert.False(handler.IsValidKillFromSource(2));
		Assert.True(handler.IsValidAbilitySource(2));
	}

	[Fact]
	public void AssassinAbilityHandler_WhenKillable_RespectsTeamFlags()
	{
		// Arrange
		AssassinStatusModel status = new(true, true, false, true, false);
		AssassinAbilityHandler handler = new(status);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new Heretic();
		ExtremeRoleManager.GameRole[4] = new SpecialDove();
		ExtremeRoleManager.GameRole[5] = new SpecialImpostor();

		// Act
		bool blockCrew = handler.IsBlockKillFrom(2);
		bool blockNeutral = handler.IsBlockKillFrom(3);
		bool blockLiberal = handler.IsBlockKillFrom(4);
		bool blockImpostor = handler.IsBlockKillFrom(5);
		bool blockUnknown = handler.IsBlockKillFrom(99);
		bool blockNull = handler.IsBlockKillFrom(null);

		// Assert
		Assert.False(blockCrew);
		Assert.True(blockNeutral);
		Assert.False(blockLiberal);
		Assert.True(blockImpostor);
		Assert.True(blockUnknown);
		Assert.False(blockNull);
	}

	[Fact]
	public void Assassin_IsBlockShowPlayingRoleInfo_RespectsFirstMeetingAndOption()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanKilled, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.IsDeadForceMeeting, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanSeeRoleBeforeFirstMeeting, 0);
		assassin.Initialize();

		// Act
		bool beforeMeeting = assassin.IsBlockShowPlayingRoleInfo();
		AssassinStatusModel status = Assert.IsType<AssassinStatusModel>(assassin.Status);
		status.UseMeeting();
		bool afterMeeting = assassin.IsBlockShowPlayingRoleInfo();

		// Assert
		Assert.False(beforeMeeting);
		Assert.True(afterMeeting);
	}

	[Fact]
	public void Assassin_ExiledAction_RegistersOnemanMeetingQueueOrStartsMeeting()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		assassin.Initialize();

		// Act
		assassin.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(OnemanMeetingSystemManager.TryGetSystem(out _));
	}

	[Fact]
	public void Marlin_GetTargetRoleSeeColor_RespectsCanSeeAssassinAndNeutralOptions()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Marlin marlin = Assert.IsType<Marlin>(manager.Roles[1]);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeAssassin, 0);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeNeutral, 1);
		marlin.Initialize();

		// Act
		Color assassinHidden = marlin.GetTargetRoleSeeColor(new Assassin(), 2);
		Color impColor = marlin.GetTargetRoleSeeColor(new SpecialImpostor(), 3);
		Color neutralColor = marlin.GetTargetRoleSeeColor(new Heretic(), 4);
		Color crewColor = marlin.GetTargetRoleSeeColor(new SpecialCrew(), 5);

		// Assert
		Assert.Equal(Palette.White, assassinHidden);
		Assert.Equal(Palette.ImpostorRed, impColor);
		Assert.Equal(ColorPalette.NeutralColor, neutralColor);
		Assert.Equal(Palette.White, crewColor);
	}

	[Fact]
	public void Marlin_GetTargetRoleSeeColor_WhenCanSeeAssassinTrue_ShowsImpostorRed()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Marlin marlin = Assert.IsType<Marlin>(manager.Roles[1]);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeAssassin, 1);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeNeutral, 0);
		marlin.Initialize();

		// Act
		Color assassinColor = marlin.GetTargetRoleSeeColor(new Assassin(), 2);
		Color neutralHidden = marlin.GetTargetRoleSeeColor(new Heretic(), 4);

		// Assert
		Assert.Equal(Palette.ImpostorRed, assassinColor);
		Assert.Equal(Palette.White, neutralHidden);
	}

	[Fact]
	public void Assassin_RolePlayerKilledAction_WhenNotForceMeeting_QueuesAssassin()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanKilled, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.IsDeadForceMeeting, 0);
		assassin.Initialize();
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		assassin.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.True(OnemanMeetingSystemManager.TryGetSystem(out _));
	}

	[Fact]
	public void Assassin_IsBlockShowMeetingRoleInfo_RespectsSeeRoleBeforeFirstMeeting()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanKilled, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.IsDeadForceMeeting, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanSeeRoleBeforeFirstMeeting, 1);
		assassin.Initialize();

		// Act
		bool beforeMeeting = assassin.IsBlockShowMeetingRoleInfo();
		AssassinStatusModel status = Assert.IsType<AssassinStatusModel>(assassin.Status);
		status.UseMeeting();
		bool afterMeeting = assassin.IsBlockShowMeetingRoleInfo();

		// Assert
		Assert.False(beforeMeeting);
		Assert.True(afterMeeting);
	}

	[Fact]
	public void Assassin_WhenServantAnotherRole_SkipsExiledAndKilledActions()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		assassin.Initialize();
		assassin.AnotherRole = new ExtremeRoles.Roles.Solo.Neutral.Queen.ServantRole(1, new ExtremeRoles.Roles.Solo.Neutral.Queen.QueenRole(), new SpecialCrew());
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		assassin.ExiledAction(this.context.LocalPlayerMock.Object);
		assassin.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		AssassinStatusModel status = Assert.IsType<AssassinStatusModel>(assassin.Status);
		Assert.True(status.IsFirstMeeting);
	}

	[Fact]
	public void Marlin_MeetingHooks_UpdateIconActiveStates()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Marlin marlin = Assert.IsType<Marlin>(manager.Roles[1]);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeAssassin, 1);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeNeutral, 0);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeLiberal, 0);
		marlin.Initialize();

		Moq.Mock<UnityEngine.GameObject> goImp = new(IntPtr.Zero);
		goImp.Setup(g => g.SetActive(Moq.It.IsAny<bool>()));
		Moq.Mock<UnityEngine.Transform> tImp = new(IntPtr.Zero);
		tImp.SetupProperty(t => t.localScale);
		Moq.Mock<PoolablePlayer> pImp = new(IntPtr.Zero);
		pImp.SetupGet(p => p.gameObject).Returns(goImp.Object);
		pImp.SetupGet(p => p.transform).Returns(tImp.Object);

		Moq.Mock<UnityEngine.GameObject> goCrew = new(IntPtr.Zero);
		goCrew.Setup(g => g.SetActive(Moq.It.IsAny<bool>()));
		Moq.Mock<PoolablePlayer> pCrew = new(IntPtr.Zero);
		pCrew.SetupGet(p => p.gameObject).Returns(goCrew.Object);

		var icons = (System.Collections.Generic.Dictionary<byte, PoolablePlayer>)typeof(Marlin)
			.GetField("PlayerIcon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(marlin)!;
		icons[2] = pImp.Object;
		icons[3] = pCrew.Object;
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();

		// Act
		marlin.IntroBeginSetUp();
		marlin.ResetOnMeetingStart();
		marlin.ResetOnMeetingEnd(null);

		// Assert
		goImp.Verify(g => g.SetActive(true), Moq.Times.Once);
		goCrew.Verify(g => g.SetActive(false), Moq.Times.AtLeastOnce);
	}
}
