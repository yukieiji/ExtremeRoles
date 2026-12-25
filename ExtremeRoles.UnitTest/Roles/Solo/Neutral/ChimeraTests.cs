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
