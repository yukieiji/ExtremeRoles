using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HereticTests : IDisposable
{
	private readonly RoleTestContext context;

	public HereticTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Guesser);
			this.context.AddCachedAudio(Sound.Type.Kill);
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
	public void CreateAbility_AndAbilityImage_LoadFromAssetBundle()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		role.IsWin = false;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		attachDummyPhysics(p2);
		attachDummyPhysics(this.context.LocalPlayerMock);

		// Act
		role.CreateAbility();
		Sprite img = role.AbilityImage;

		// Assert
		Assert.NotNull(role.Button);
		Assert.NotNull(img);
	}

	[Fact]
	public void ModifiedWinPlayer_WhenImpostorWin_AddsPlayer()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		WinnerContainer impWin = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.ImpostorsByKill, in impWin);

		// Assert
		Assert.True(impWin.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void ModifiedWinPlayer_WhenCrewmateWin_DoesNotAddPlayer()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		WinnerContainer crewWin = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in crewWin);

		// Assert
		Assert.False(crewWin.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void IsSameTeam_WhenCannotKillImpostor_ReturnsTrueForImpostor()
	{
		// Arrange
		Heretic ally = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		SpecialImpostor imp = new();

		// Act
		bool allyWithImp = ally.IsSameTeam(imp);

		// Assert
		Assert.True(allyWithImp);
	}

	[Fact]
	public void IsSameTeam_WhenCanKillImpostor_ReturnsFalseForImpostor()
	{
		// Arrange
		Heretic killer = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, true, false);
		SpecialImpostor imp = new();

		// Act
		bool killerWithImp = killer.IsSameTeam(imp);

		// Assert
		Assert.False(killerWithImp);
	}

	[Fact]
	public void IntroEndSetUp_WhenUseVentTrue_UnlinksAllVents()
	{
		// Arrange
		Heretic role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Heretic.Option.UseVent, 1);
		role.Initialize();
		Mock<Vent> vent = new(IntPtr.Zero);
		vent.SetupProperty(v => v.Right, vent.Object);
		vent.SetupProperty(v => v.Center, vent.Object);
		vent.SetupProperty(v => v.Left, vent.Object);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppReferenceArray<Vent>([vent.Object]));
		this.context.SetShipStatus(ship.Object);

		// Act
		role.IntroEndSetUp();

		// Assert
		Assert.Null(vent.Object.Right);
		Assert.Null(vent.Object.Center);
		Assert.Null(vent.Object.Left);
	}

	[Fact]
	public void Update_WhenHasTaskAndTaskComplete_EnablesSeeImpostorAndMeetingCall()
	{
		// Arrange
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, true);
		this.context.SetOptionSelection(role.Loader, Heretic.Option.SeeImpostorTaskGage, 5);
		this.context.SetOptionSelection(role.Loader, Heretic.Option.MeetingButtonTaskGage, 5);
		role.Initialize();
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(true);
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		Color impColor = role.GetTargetRoleSeeColor(new SpecialImpostor(), 2);

		// Assert
		Assert.True(role.CanCallMeeting);
		Assert.Equal(Palette.ImpostorRed, impColor);
	}

	[Fact]
	public void UseAbility_TaskPhaseTarget_MarksTargetWithCrossTag()
	{
		// Arrange
		Heretic taskTarget = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhaseTarget, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		attachDummyPhysics(p2);
		attachDummyPhysics(this.context.LocalPlayerMock);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);
		taskTarget.IsAbilityUse();

		// Act
		bool targetUsed = taskTarget.UseAbility();
		string tag = taskTarget.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.True(targetUsed);
		Assert.Contains("×", tag);
	}

	[Fact]
	public void UseAbility_TaskPhaseKill_SendsTargetKillAndSuicideRpcs()
	{
		// Arrange
		Heretic taskKill = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, true, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		attachDummyPhysics(p2);
		attachDummyPhysics(this.context.LocalPlayerMock);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);
		taskKill.IsAbilityUse();
		this.context.ResetRpcBuffers();

		// Act
		bool killUsed = taskKill.UseAbility();

		// Assert
		Assert.True(killUsed);
		Assert.True(this.context.StartRpcCallCount >= 2);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				It.IsAny<Hazel.SendOption>(),
				It.IsAny<int>()),
			Times.AtLeast(2));
	}

	[Fact]
	public void IsAbilityUse_WhenExiledMode_ReturnsFalse()
	{
		// Arrange
		Heretic exiledMode = createInitializedHeretic(Heretic.KillMode.AbilityOnExiled, false, false);

		// Act
		bool exiledCanUse = exiledMode.IsAbilityUse();

		// Assert
		Assert.False(exiledCanUse);
	}

	[Fact]
	public void IsAbilityUse_WhenOnlyImpostorInRangeAndCannotKillImpostor_ReturnsFalse()
	{
		// Arrange
		Heretic taskKill = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);

		// Act
		bool impTargetBlocked = taskKill.IsAbilityUse();

		// Assert
		Assert.False(impTargetBlocked);
	}

	[Fact]
	public void UseAbility_WhenNoTargetSet_ReturnsFalse()
	{
		// Arrange
		Heretic taskKill = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);

		// Act
		bool noTargetUse = taskKill.UseAbility();

		// Assert
		Assert.False(noTargetUse);
	}

	[Fact]
	public void UseAbility_WhenMeetingMode_ReturnsFalse()
	{
		// Arrange
		Heretic meetingMode = createInitializedHeretic(Heretic.KillMode.AbilityOnMeeting, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		typeof(Heretic).GetField("target", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(meetingMode, p2.Object);

		// Act
		bool meetingUse = meetingMode.UseAbility();

		// Assert
		Assert.False(meetingUse);
	}

	[Fact]
	public void IsAbilityUse_WhenCrewTargetInRange_ReturnsTrue()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.5f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);
		PlayerCache.AddPlayerControl(p2.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenNoMarkedTarget_SelectsRandomAliveValidPlayer()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnExiled, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingEnd(this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)2, this.context.WrittenBytes);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenTaskMode_DoesNotSendRpc()
	{
		// Arrange
		Heretic taskMode = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		this.context.ResetRpcBuffers();

		// Act
		taskMode.ResetOnMeetingEnd(this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenNotExiled_DoesNotSendRpc()
	{
		// Arrange
		Heretic exiledMode = createInitializedHeretic(Heretic.KillMode.AbilityOnExiled, false, false);
		this.context.ResetRpcBuffers();

		// Act
		exiledMode.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenExiled_ExilesMarkedTarget()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhaseTarget, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Marked", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);
		role.IsAbilityUse();
		role.UseAbility();
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingEnd(this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)2, this.context.WrittenBytes);
	}

	[Fact]
	public void MeetingButtonAbility_BlocksSelfAndAllowsValidTarget()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnMeeting, true, false);
		Mock<PlayerVoteArea> selfPva = new(IntPtr.Zero);
		selfPva.SetupGet(p => p.PlayerId).Returns(createPlayerId(1));
		Mock<PlayerVoteArea> targetPva = new(IntPtr.Zero);
		targetPva.SetupGet(p => p.PlayerId).Returns(createPlayerId(2));
		targetPva.SetupGet(p => p.AmDead).Returns(false);
		var prevIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		Mock<InnerNet.MockPlayerIdop_ImplicitHelper> idToByte = new();
		idToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>())).Returns((InnerNet.PlayerId id) => id.Value);
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = idToByte.Object;
		try
		{
			// Act
			bool selfBlocked = role.IsBlockMeetingButtonAbility(selfPva.Object);
			bool targetBlocked = role.IsBlockMeetingButtonAbility(targetPva.Object);

			// Assert
			Assert.True(selfBlocked);
			Assert.False(targetBlocked);
		}
		finally
		{
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = prevIdToByte!;
		}
	}

	[Fact]
	public void MeetingButtonAbility_Action_SendsMeetingKillRpc()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnMeeting, true, false);
		Mock<PlayerVoteArea> targetPva = new(IntPtr.Zero);
		targetPva.SetupGet(p => p.PlayerId).Returns(createPlayerId(2));
		targetPva.SetupGet(p => p.AmDead).Returns(false);
		var prevIdToByte = InnerNet.MockPlayerIdop_ImplicitHelper.Instance;
		Mock<InnerNet.MockPlayerIdop_ImplicitHelper> idToByte = new();
		idToByte.Setup(h => h.Invoke(It.IsAny<InnerNet.PlayerId>())).Returns((InnerNet.PlayerId id) => id.Value);
		InnerNet.MockPlayerIdop_ImplicitHelper.Instance = idToByte.Object;
		try
		{
			this.context.ResetRpcBuffers();

			// Act
			role.CreateAbilityAction(targetPva.Object)();

			// Assert
			Assert.True(this.context.StartRpcCallCount >= 1);
			Assert.Contains((byte)2, this.context.WrittenBytes);
		}
		finally
		{
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = prevIdToByte!;
		}
	}

	[Theory]
	[InlineData(Heretic.KillMode.AbilityOnTaskPhase, true)]
	[InlineData(Heretic.KillMode.AbilityOnTaskPhaseTarget, true)]
	[InlineData(Heretic.KillMode.AbilityOnMeeting, false)]
	public void HereticKillModeActive_IsActiveOnlyForTaskPhaseModes(Heretic.KillMode mode, bool expected)
	{
		// Arrange
		Heretic role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, RoleCommonOption.SpawnRate, 1);
		this.context.SetOptionSelection(role.Loader, Heretic.Option.KillMode, (int)mode);
		role.Loader.TryGet(Heretic.Option.KillMode, out var opt);
		Assert.NotNull(opt);
		HereticKillModeActive activator = new(opt);

		// Act
		bool isActive = activator.IsActive;

		// Assert
		Assert.Equal(expected, isActive);
	}

	private static void attachDummyPhysics(Mock<PlayerControl> playerMock)
	{
		Mock<PlayerPhysics> physicsMock = new(IntPtr.Zero);
		Mock<PlayerAnimations> animMock = new(IntPtr.Zero);
		animMock.Setup(a => a.IsPlayingAnyLadderAnimation()).Returns(false);
		animMock.Setup(a => a.IsPlayingEnterVentAnimation()).Returns(false);
		physicsMock.SetupGet(p => p.Animations).Returns(animMock.Object);
		playerMock.SetupGet(p => p.MyPhysics).Returns(physicsMock.Object);
	}

	private Heretic createInitializedHeretic(Heretic.KillMode mode, bool canKillImp, bool hasTask)
	{
		Heretic role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Heretic.Option.KillMode, (int)mode);
		this.context.SetOptionSelection(role.Loader, Heretic.Option.CanKillImpostor, canKillImp ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Heretic.Option.HasTask, hasTask ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static InnerNet.PlayerId createPlayerId(byte id)
	{
		object boxed = default(InnerNet.PlayerId);
		typeof(InnerNet.PlayerId)
			.GetField("Value", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)!
			.SetValue(boxed, id);
		return (InnerNet.PlayerId)boxed;
	}
}
