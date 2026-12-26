using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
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
		try
		{
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		}
		catch
		{
			this.context.Dispose();
			throw;
		}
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
		Assert.True(role.UseVent);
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
	public void OnRemoveShadow_WhenTuckerIdDoesNotMatch_LeavesKillCoolTimeUnchanged()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(15.0f, false, 0, false));
		role.KillCoolTime = 20.0f;

		// Act
		role.OnRemoveShadow(99, 5.0f, false);

		// Assert
		Assert.Equal(20.0f, role.KillCoolTime, 3);
	}

	[Fact]
	public void IsBlockShowRoleInfo_WhenTuckerAlive_ReturnsTrue()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(20.0f, false, 0, false));

		// Act
		bool blockedMeeting = role.IsBlockShowMeetingRoleInfo();
		bool blockedPlaying = role.IsBlockShowPlayingRoleInfo();

		// Assert
		Assert.True(blockedMeeting);
		Assert.True(blockedPlaying);
	}

	[Fact]
	public void IsBlockShowRoleInfo_WhenTuckerDead_ReturnsFalse()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(20.0f, false, 0, false));
		ChimeraStatus status = Assert.IsType<ChimeraStatus>(role.Status);
		status.IsTuckerDead = true;

		// Act
		bool blockedMeeting = role.IsBlockShowMeetingRoleInfo();
		bool blockedPlaying = role.IsBlockShowPlayingRoleInfo();

		// Assert
		Assert.False(blockedMeeting);
		Assert.False(blockedPlaying);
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
	public void Update_WhenNonTaskPhase_ResetsActiveReviver()
	{
		// Arrange
		setupHudChat();
		TuckerRole tucker = createTucker();
		var (_, tuckerInfo) = RoleTestContext.CreatePlayerMock(2, "Tucker", Vector3.zero, false, false);
		var (chimeraPc, _) = RoleTestContext.CreatePlayerMock(3, "Chimera", Vector3.zero, true, false);
		ChimeraRole role = new(tucker.Loader, tuckerInfo.Object, createOption(15.0f, false, 0, false));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		role.Update(chimeraPc.Object);
		Mock<GameObject> resurrectTextGo = Mock.Get(this.context.KillButtonMock.Object.cooldownTimerText.gameObject);
		resurrectTextGo.Invocations.Clear();
		this.context.SetProgressState(GameProgressSystem.Progress.None);

		// Act
		role.Update(chimeraPc.Object);

		// Assert
		resurrectTextGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void Update_WhenTaskPhaseAndChimeraDeadAndTuckerAlive_StartsReviving()
	{
		// Arrange
		Mock<GameObject> chatGo = setupHudChat();
		TuckerRole tucker = createTucker();
		var (_, tuckerInfo) = RoleTestContext.CreatePlayerMock(2, "Tucker", Vector3.zero, false, false);
		var (chimeraPc, _) = RoleTestContext.CreatePlayerMock(3, "Chimera", Vector3.zero, true, false);
		ChimeraRole role = new(tucker.Loader, tuckerInfo.Object, createOption(15.0f, false, 0, false));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		// Act
		role.Update(chimeraPc.Object);

		// Assert
		chatGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void RemoveTucker_OnNextTaskUpdate_MarksTuckerDeadAndAppliesKillCoolOffset()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		var (_, tuckerInfo) = RoleTestContext.CreatePlayerMock(2, "Tucker", Vector3.zero, false, false);
		var (chimeraPc, _) = RoleTestContext.CreatePlayerMock(3, "Chimera", Vector3.zero, true, false);
		ChimeraRole role = new(tucker.Loader, tuckerInfo.Object, createOption(20.0f, false, 0, false));
		ChimeraStatus status = Assert.IsType<ChimeraStatus>(role.Status);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		role.RemoveTucker();

		// Act
		role.Update(chimeraPc.Object);

		// Assert
		Assert.True(status.IsTuckerDead);
		Assert.Equal(25.0f, role.KillCoolTime, 3);
	}

	[Fact]
	public void GetFullDescription_AfterRemoveTucker_DropsTuckerPlayerName()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("ChimeraFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("Chimera:{0}");
		this.context.TranslationMock
			.Setup(t => t.GetString("ChimeraFullDescription", It.IsAny<string>(), It.IsAny<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>>()))
			.Returns("Chimera:{0}");
		TuckerRole tucker = createTucker();
		var (_, tuckerInfo) = RoleTestContext.CreatePlayerMock(2, "TuckerName", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("TuckerName");
		tuckerInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		ChimeraRole role = new(tucker.Loader, tuckerInfo.Object, createOption(15.0f, false, 0, false));
		string beforeRemove = role.GetFullDescription();

		// Act
		role.RemoveTucker();
		string afterRemove = role.GetFullDescription();

		// Assert
		Assert.Contains("TuckerName", beforeRemove);
		Assert.DoesNotContain("TuckerName", afterRemove);
		Assert.NotEqual(beforeRemove, afterRemove);
	}

	[Fact]
	public void IsSameTeam_ReturnsTrueForMatchingTuckerAndFalseForCrew()
	{
		// Arrange
		TuckerRole tucker = createTucker();
		tucker.SetControlId(1);
		ChimeraRole role = new(tucker.Loader, this.context.LocalPlayerInfoMock.Object, createOption(15.0f, false, 0, false));
		role.SetControlId(1);

		// Act
		bool sameWithTucker = role.IsSameTeam(tucker);
		bool sameWithCrew = role.IsSameTeam(new SpecialCrew());

		// Assert
		Assert.True(sameWithTucker);
		Assert.False(sameWithCrew);
	}

	private Mock<GameObject> setupHudChat()
	{
		Mock<GameObject> chatGo = new(IntPtr.Zero);
		chatGo.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<ChatController> chat = new(IntPtr.Zero);
		chat.SetupGet(c => c.gameObject).Returns(chatGo.Object);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);
		return chatGo;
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
