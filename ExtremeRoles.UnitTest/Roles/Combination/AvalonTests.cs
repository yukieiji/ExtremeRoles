using System;
using System.Collections.Generic;
using System.Reflection;

using Moq;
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
using ExtremeRoles.Roles.Solo.Neutral.Queen;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AvalonTests : IDisposable
{
	private readonly RoleTestContext context;

	public AvalonTests()
	{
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

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void AssassinAbilityHandler_WhenCannotBeKilled_BlocksKillFromSource(bool useNullSource)
	{
		// Arrange
		AssassinStatusModel status = new(false, false, false, false, false);
		AssassinAbilityHandler handler = new(status);
		byte? source = useNullSource ? null : (byte)2;

		// Act
		bool blocked = handler.IsBlockKillFrom(source);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void AssassinAbilityHandler_WhenCannotBeKilled_IsValidKillFromSourceReturnsFalse()
	{
		// Arrange
		AssassinStatusModel status = new(false, false, false, false, false);
		AssassinAbilityHandler handler = new(status);

		// Act
		bool isValid = handler.IsValidKillFromSource(2);

		// Assert
		Assert.False(isValid);
	}

	[Fact]
	public void AssassinAbilityHandler_IsValidAbilitySource_AlwaysReturnsTrue()
	{
		// Arrange
		AssassinStatusModel status = new(false, false, false, false, false);
		AssassinAbilityHandler handler = new(status);

		// Act
		bool isValid = handler.IsValidAbilitySource(2);

		// Assert
		Assert.True(isValid);
	}

	[Theory]
	[InlineData(2, false)]
	[InlineData(3, true)]
	[InlineData(4, false)]
	[InlineData(5, true)]
	[InlineData(99, true)]
	public void AssassinAbilityHandler_WhenKillable_RespectsTeamFlags(byte sourceId, bool expectedBlocked)
	{
		// Arrange
		AssassinStatusModel status = new(true, true, false, true, false);
		AssassinAbilityHandler handler = new(status);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new Heretic();
		ExtremeRoleManager.GameRole[4] = new SpecialDove();
		ExtremeRoleManager.GameRole[5] = new SpecialImpostor();

		// Act
		bool blocked = handler.IsBlockKillFrom(sourceId);

		// Assert
		Assert.Equal(expectedBlocked, blocked);
	}

	[Fact]
	public void AssassinAbilityHandler_WhenKillableAndNullSource_ReturnsFalse()
	{
		// Arrange
		AssassinStatusModel status = new(true, true, false, true, false);
		AssassinAbilityHandler handler = new(status);

		// Act
		bool blocked = handler.IsBlockKillFrom(null);

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void Assassin_IsBlockShowPlayingRoleInfo_BeforeFirstMeeting_ReturnsFalse()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		this.context.SetOptionSelection(manager.Roles[0].Loader, Assassin.AssassinOption.CanKilled, 1);
		this.context.SetOptionSelection(manager.Roles[0].Loader, Assassin.AssassinOption.IsDeadForceMeeting, 1);
		this.context.SetOptionSelection(manager.Roles[0].Loader, Assassin.AssassinOption.CanSeeRoleBeforeFirstMeeting, 0);
		assassin.Initialize();

		// Act
		bool blocked = assassin.IsBlockShowPlayingRoleInfo();

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void Assassin_IsBlockShowPlayingRoleInfo_AfterFirstMeetingWhenDisabled_ReturnsTrue()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanKilled, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.IsDeadForceMeeting, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanSeeRoleBeforeFirstMeeting, 0);
		assassin.Initialize();
		AssassinStatusModel status = Assert.IsType<AssassinStatusModel>(assassin.Status);
		status.UseMeeting();

		// Act
		bool blocked = assassin.IsBlockShowPlayingRoleInfo();

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void Assassin_ExiledAction_StartsAssassinOnemanMeeting()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		assassin.Initialize();

		// Act
		assassin.ExiledAction(this.context.LocalPlayerMock.Object);
		bool hasSystem = OnemanMeetingSystemManager.TryGetSystem(out OnemanMeetingSystemManager? system);

		// Assert
		Assert.True(hasSystem);
		Assert.NotNull(system);
		Assert.True(OnemanMeetingSystemManager.IsActive);
		Assert.Equal(this.context.LocalPlayerMock.Object.PlayerId, system.Caller);
		Assert.True(system.IsActiveMeeting<AssassinAssassinateTargetMeeting>());
		Assert.True(system.ActivateChatOverride);
		AssassinStatusModel status = Assert.IsType<AssassinStatusModel>(assassin.Status);
		Assert.False(status.IsFirstMeeting);
	}

	[Fact]
	public void Assassin_RolePlayerKilledAction_WhenForceMeetingTrue_StartsMeetingWithKillerAsReporter()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanKilled, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.IsDeadForceMeeting, 1);
		assassin.Initialize();
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		assassin.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		bool hasSystem = OnemanMeetingSystemManager.TryGetSystem(out OnemanMeetingSystemManager? system);

		// Assert
		Assert.True(hasSystem);
		Assert.NotNull(system);
		Assert.True(OnemanMeetingSystemManager.IsActive);
		Assert.Equal(this.context.LocalPlayerMock.Object.PlayerId, system.Caller);
		Assert.True(system.IsActiveMeeting<AssassinAssassinateTargetMeeting>());
		killer.Verify(p => p.ReportDeadBody(this.context.LocalPlayerInfoMock.Object), Times.Once);
	}

	[Fact]
	public void Assassin_RolePlayerKilledAction_WhenNotForceMeeting_QueuesAssassinWithoutStarting()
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
		bool hasSystem = OnemanMeetingSystemManager.TryGetSystem(out OnemanMeetingSystemManager? system);

		// Assert
		Assert.True(hasSystem);
		Assert.NotNull(system);
		Assert.False(OnemanMeetingSystemManager.IsActive);
		Queue<(byte, OnemanMeetingSystemManager.Type)> queue = (Queue<(byte, OnemanMeetingSystemManager.Type)>)typeof(OnemanMeetingSystemManager)
			.GetField("meetingQueue", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(system)!;
		Assert.Single(queue);
		Assert.Equal((this.context.LocalPlayerMock.Object.PlayerId, OnemanMeetingSystemManager.Type.Assassin), queue.Peek());
		killer.Verify(p => p.ReportDeadBody(It.IsAny<NetworkedPlayerInfo>()), Times.Never);
	}

	[Fact]
	public void Assassin_IsBlockShowMeetingRoleInfo_BeforeFirstMeetingWhenSeeBeforeTrue_ReturnsFalse()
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
		bool blocked = assassin.IsBlockShowMeetingRoleInfo();

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void Assassin_IsBlockShowMeetingRoleInfo_AfterFirstMeetingWhenSeeBeforeTrue_ReturnsTrue()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanKilled, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.IsDeadForceMeeting, 1);
		this.context.SetOptionSelection(assassin.Loader, Assassin.AssassinOption.CanSeeRoleBeforeFirstMeeting, 1);
		assassin.Initialize();
		AssassinStatusModel status = Assert.IsType<AssassinStatusModel>(assassin.Status);
		status.UseMeeting();

		// Act
		bool blocked = assassin.IsBlockShowMeetingRoleInfo();

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void Assassin_WhenServantAnotherRole_ExiledActionDoesNotStartMeeting()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		assassin.Initialize();
		assassin.AnotherRole = new ServantRole(1, new QueenRole(), new SpecialCrew());

		// Act
		assassin.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		AssassinStatusModel status = Assert.IsType<AssassinStatusModel>(assassin.Status);
		Assert.True(status.IsFirstMeeting);
		Assert.False(OnemanMeetingSystemManager.IsActive);
	}

	[Fact]
	public void Assassin_WhenServantAnotherRole_RolePlayerKilledActionDoesNotStartOrQueueMeeting()
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Assassin assassin = Assert.IsType<Assassin>(manager.Roles[0]);
		assassin.Initialize();
		assassin.AnotherRole = new ServantRole(1, new QueenRole(), new SpecialCrew());
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		assassin.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		bool hasSystem = OnemanMeetingSystemManager.TryGetSystem(out OnemanMeetingSystemManager? system);

		// Assert
		Assert.True(hasSystem);
		Assert.NotNull(system);
		Queue<(byte, OnemanMeetingSystemManager.Type)> queue = (Queue<(byte, OnemanMeetingSystemManager.Type)>)typeof(OnemanMeetingSystemManager)
			.GetField("meetingQueue", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(system)!;
		Assert.Empty(queue);
		Assert.False(OnemanMeetingSystemManager.IsActive);
	}

	public enum ExpectedSeeColor
	{
		White,
		ImpostorRed,
		NeutralColor,
	}

	[Theory]
	[InlineData(false, true, ExtremeRoleId.Assassin, ExpectedSeeColor.White)]
	[InlineData(false, true, ExtremeRoleId.SpecialImpostor, ExpectedSeeColor.ImpostorRed)]
	[InlineData(false, true, ExtremeRoleId.Heretic, ExpectedSeeColor.NeutralColor)]
	[InlineData(false, true, ExtremeRoleId.SpecialCrew, ExpectedSeeColor.White)]
	[InlineData(true, false, ExtremeRoleId.Assassin, ExpectedSeeColor.ImpostorRed)]
	[InlineData(true, false, ExtremeRoleId.Heretic, ExpectedSeeColor.White)]
	public void Marlin_GetTargetRoleSeeColor_RespectsOptions(
		bool canSeeAssassin,
		bool canSeeNeutral,
		ExtremeRoleId targetId,
		ExpectedSeeColor expectedColor)
	{
		// Arrange
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Marlin marlin = Assert.IsType<Marlin>(manager.Roles[1]);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeAssassin, canSeeAssassin ? 1 : 0);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeNeutral, canSeeNeutral ? 1 : 0);
		marlin.Initialize();
		ExtremeRoles.Roles.API.SingleRoleBase targetRole = targetId switch
		{
			ExtremeRoleId.Assassin => new Assassin(),
			ExtremeRoleId.SpecialImpostor => new SpecialImpostor(),
			ExtremeRoleId.Heretic => new Heretic(),
			_ => new SpecialCrew(),
		};
		Color expected = expectedColor switch
		{
			ExpectedSeeColor.ImpostorRed => Palette.ImpostorRed,
			ExpectedSeeColor.NeutralColor => ColorPalette.NeutralColor,
			_ => Palette.White,
		};

		// Act
		Color actual = marlin.GetTargetRoleSeeColor(targetRole, 2);

		// Assert
		Assert.Equal(expected, actual);
	}

	[Fact]
	public void Marlin_ResetOnMeetingStart_HidesPlayerIcons()
	{
		// Arrange
		Marlin marlin = createInitializedMarlin(true, false, false);
		Mock<GameObject> goImp = createIconMock(marlin, 2, out _);
		Mock<GameObject> goCrew = createIconMock(marlin, 3, out _);

		// Act
		marlin.ResetOnMeetingStart();

		// Assert
		goImp.Verify(g => g.SetActive(false), Times.Once);
		goCrew.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void Marlin_ResetOnMeetingEnd_ShowsImpostorAndHidesCrewmate()
	{
		// Arrange
		Marlin marlin = createInitializedMarlin(true, false, false);
		Mock<GameObject> goImp = createIconMock(marlin, 2, out _);
		Mock<GameObject> goCrew = createIconMock(marlin, 3, out _);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();

		// Act
		marlin.ResetOnMeetingEnd(null);

		// Assert
		goImp.Verify(g => g.SetActive(true), Times.Once);
		goCrew.Verify(g => g.SetActive(false), Times.Once);
	}

	[Theory]
	[InlineData(true, true)]
	[InlineData(false, false)]
	public void Marlin_ResetOnMeetingEnd_RespectsCanSeeLiberalOption(bool canSeeLiberal, bool expectedVisible)
	{
		// Arrange
		Marlin marlin = createInitializedMarlin(true, false, canSeeLiberal);
		Mock<GameObject> goLiberal = createIconMock(marlin, 4, out _);
		ExtremeRoleManager.GameRole[4] = new SpecialDove();

		// Act
		marlin.ResetOnMeetingEnd(null);

		// Assert
		goLiberal.Verify(g => g.SetActive(expectedVisible), Times.Once);
	}

	private Marlin createInitializedMarlin(bool canSeeAssassin, bool canSeeNeutral, bool canSeeLiberal)
	{
		AvalonRole manager = new();
		manager.CreateRoleAllOption();
		Marlin marlin = Assert.IsType<Marlin>(manager.Roles[1]);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeAssassin, canSeeAssassin ? 1 : 0);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeNeutral, canSeeNeutral ? 1 : 0);
		this.context.SetOptionSelection(marlin.Loader, Marlin.MarlinOption.CanSeeLiberal, canSeeLiberal ? 1 : 0);
		marlin.Initialize();
		return marlin;
	}

	private static Mock<GameObject> createIconMock(Marlin marlin, byte playerId, out Mock<Transform> transformMock)
	{
		Mock<GameObject> goMock = new(IntPtr.Zero);
		goMock.Setup(g => g.SetActive(It.IsAny<bool>()));
		transformMock = new Mock<Transform>(IntPtr.Zero);
		transformMock.SetupProperty(t => t.localScale);
		Mock<PoolablePlayer> poolMock = new(IntPtr.Zero);
		poolMock.SetupGet(p => p.gameObject).Returns(goMock.Object);
		poolMock.SetupGet(p => p.transform).Returns(transformMock.Object);
		Dictionary<byte, PoolablePlayer> icons = (Dictionary<byte, PoolablePlayer>)typeof(Marlin)
			.GetField("PlayerIcon", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(marlin)!;
		icons[playerId] = poolMock.Object;
		return goMock;
	}
}
