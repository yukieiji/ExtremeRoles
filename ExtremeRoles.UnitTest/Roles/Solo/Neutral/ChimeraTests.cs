using System;

using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.Solo.Neutral.Tucker;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ChimeraTests : IDisposable
{
	private readonly RoleTestContext context;

	public ChimeraTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void Constructor_SetsExpectedRoleIdAndKillCoolOptions()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole.Option option = createOption(20.0f, true, 1, true);

		// Act
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, option);

		// Assert
		Assert.Equal(ExtremeRoleId.Chimera, role.Core.Id);
		Assert.True(role.HasOtherKillCool);
		Assert.Equal(20.0f, role.KillCoolTime, 3);
		Assert.True(role.HasOtherKillRange);
		Assert.Equal(1, role.KillRange);
		Assert.True(role.CanUseVent());
	}

	[Fact]
	public void OnRemoveShadow_WhenMatchingTucker_ReducesKillCoolRespectingMinClamp()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(20.0f, false, 0, false));
		role.KillCoolTime = 25.0f;

		// Act
		role.OnRemoveShadow(this.context.LocalPlayerInfoMock.Object.PlayerId, 10.0f, false);

		// Assert
		Assert.Equal(20.0f, role.KillCoolTime, 3);
	}

	[Fact]
	public void OnRemoveShadow_WhenReduceInitAllowed_ClampsToPointZeroOne()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(20.0f, false, 0, false));

		// Act
		role.OnRemoveShadow(this.context.LocalPlayerInfoMock.Object.PlayerId, 50.0f, true);

		// Assert
		Assert.Equal(0.01f, role.KillCoolTime, 3);
	}

	[Fact]
	public void IsBlockShowRoleInfo_WhenTuckerAlive_ReturnsTrue_WhenDead_ReturnsFalse()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(20.0f, false, 0, false));

		// Act
		bool blockedWhenAlive = role.IsBlockShowMeetingRoleInfo();
		bool playingBlockedWhenAlive = role.IsBlockShowPlayingRoleInfo();
		ChimeraStatus status = Assert.IsType<ChimeraStatus>(role.Status);
		status.IsTuckerDead = true;
		bool blockedWhenDead = role.IsBlockShowMeetingRoleInfo();

		// Assert
		Assert.True(blockedWhenAlive);
		Assert.True(playingBlockedWhenAlive);
		Assert.False(blockedWhenDead);
	}

	[Fact]
	public void GetTargetRoleSeeColor_ForOwningTucker_ReturnsTuckerColor()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(20.0f, false, 0, false));

		// Act
		Color seeColor = role.GetTargetRoleSeeColor(tucker, this.context.LocalPlayerInfoMock.Object.PlayerId);

		// Assert
		Assert.Equal(ColorPalette.TuckerMerdedoie, seeColor);
	}

	[Fact]
	public void AllReset_WhenLocalPlayer_ResetsKillCoolTimeToInitialValue()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(18.0f, false, 0, false));
		role.KillCoolTime = 30.0f;

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(18.0f, role.KillCoolTime, 3);
	}

	[Fact]
	public void Update_AndRemoveTucker_HandleTaskPhaseTuckerDeathAndRevive()
	{
		// Arrange
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context.SetShipStatus(new Moq.Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetProgressState(ExtremeRoles.Module.SystemType.GameProgressSystem.Progress.Task);
		Moq.Mock<GameObject> chatGo = new(IntPtr.Zero);
		Moq.Mock<ChatController> chat = new(IntPtr.Zero);
		chat.SetupGet(c => c.gameObject).Returns(chatGo.Object);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);
		TuckerRole tucker = createTucker();
		var (tuckerPc, tuckerInfo) = RoleTestContext.CreatePlayerMock(2, "Tucker", Vector3.zero, false, false);
		var (chimeraPc, chimeraInfo) = RoleTestContext.CreatePlayerMock(3, "Chimera", Vector3.zero, true, false);
		ChimeraRole role = new(tucker.Loader, tuckerInfo.Object, createOption(15.0f, false, 0, false));
		role.SetControlId(1);
		tucker.SetControlId(1);
		ChimeraStatus status = Assert.IsType<ChimeraStatus>(role.Status);

		// Act - non-task phase resets reviver
		this.context.SetProgressState(ExtremeRoles.Module.SystemType.GameProgressSystem.Progress.None);
		role.Update(chimeraPc.Object);

		// Act - task phase with dead chimera & living tucker starts reviving
		this.context.SetProgressState(ExtremeRoles.Module.SystemType.GameProgressSystem.Progress.Task);
		role.Update(chimeraPc.Object);

		// Act - wrong tucker id on OnRemoveShadow does nothing
		role.KillCoolTime = 20.0f;
		role.OnRemoveShadow(99, 5.0f, false);
		float afterWrongId = role.KillCoolTime;

		// Act - RemoveTucker triggers IsTuckerDead and offset
		Moq.Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("Tucker");
		tuckerInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		string descWithTucker = role.GetFullDescription();
		role.RemoveTucker();
		string descWithoutTucker = role.GetFullDescription();
		role.Update(chimeraPc.Object);
		role.AllReset(chimeraPc.Object);

		// Assert
		Assert.Equal(20.0f, afterWrongId, 3);
		Assert.True(status.IsTuckerDead);
		Assert.Equal(25.0f, role.KillCoolTime, 3);
		Assert.True(role.IsSameTeam(tucker));
		Assert.False(role.IsSameTeam(new ExtremeRoles.Roles.Solo.Crewmate.SpecialCrew()));
		Assert.NotEmpty(descWithTucker);
		Assert.NotEmpty(descWithoutTucker);
	}

	private static TuckerRole createTucker()
	{
		TuckerRole role = new();
		role.CreateRoleAllOption();
		return role;
	}

	private static ChimeraRole.Option createOption(float killCool, bool otherRange, int range, bool vent)
	{
		return new ChimeraRole.Option(
			new ChimeraRole.KillOption(killCool, otherRange, range),
			new ChimeraRole.VisionOption(false, 1.0f, false),
			5.0f,
			2.0f,
			10.0f,
			vent);
	}
}
