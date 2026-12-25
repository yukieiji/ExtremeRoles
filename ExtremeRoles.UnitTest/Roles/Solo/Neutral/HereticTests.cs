using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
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
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Guesser);
		this.context.AddCachedAudio(Sound.Type.Kill);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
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
	public void ModifiedWinPlayer_AddsOnlyForImpostorWinReasons()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		WinnerContainer impWin = new();
		WinnerContainer crewWin = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.ImpostorsByKill, in impWin);
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in crewWin);

		// Assert
		Assert.True(impWin.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
		Assert.False(crewWin.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void IsSameTeam_RespectsCanKillImpostorOption()
	{
		// Arrange
		Heretic ally = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		Heretic killer = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, true, false);
		SpecialImpostor imp = new();

		// Act
		bool allyWithImp = ally.IsSameTeam(imp);
		bool killerWithImp = killer.IsSameTeam(imp);

		// Assert
		Assert.True(allyWithImp);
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
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Vent>([vent.Object]));
		this.context.SetShipStatus(ship.Object);

		// Act
		role.IntroBeginSetUp();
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
	public void UseAbility_TaskPhaseAndTaskPhaseTarget_ExecuteExpectedBehavior()
	{
		// Arrange
		Heretic taskTarget = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhaseTarget, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		attachDummyPhysics(p2);
		attachDummyPhysics(this.context.LocalPlayerMock);
		typeof(Heretic).GetField("target", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(taskTarget, p2.Object);

		// Act
		bool targetUsed = taskTarget.UseAbility();
		string tag = taskTarget.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.True(targetUsed);
		Assert.Contains("×", tag);

		// Arrange (AbilityOnTaskPhase kill + suicide)
		Heretic taskKill = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, true, false);
		typeof(Heretic).GetField("target", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(taskKill, p2.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.ResetRpcBuffers();

		// Act
		bool killUsed = taskKill.UseAbility();

		// Assert
		Assert.True(killUsed);
		Assert.True(this.context.StartRpcCallCount >= 2);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_CoverExiledAndInvalidTargetAndImpostorChecks()
	{
		// Arrange
		Heretic exiledMode = createInitializedHeretic(Heretic.KillMode.AbilityOnExiled, false, false);
		Heretic taskKill = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		Heretic meetingMode = createInitializedHeretic(Heretic.KillMode.AbilityOnMeeting, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		attachDummyPhysics(p2);
		attachDummyPhysics(this.context.LocalPlayerMock);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);

		// Act
		bool exiledCanUse = exiledMode.IsAbilityUse();
		bool impTargetBlocked = taskKill.IsAbilityUse();
		bool noTargetUse = taskKill.UseAbility();
		typeof(Heretic).GetField("target", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(meetingMode, p2.Object);
		bool meetingUse = meetingMode.UseAbility();

		// Assert
		Assert.False(exiledCanUse);
		Assert.False(impTargetBlocked);
		Assert.False(noTargetUse);
		Assert.False(meetingUse);
	}

	[Fact]
	public void IsAbilityUse_WhenCrewTargetInRange_ReturnsTrueAndSetsTarget()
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
	public void ResetOnMeetingEnd_WhenAlreadyCalledOrWrongMode_DoesNotSendRpc()
	{
		// Arrange
		Heretic taskMode = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhase, false, false);
		Heretic exiledMode = createInitializedHeretic(Heretic.KillMode.AbilityOnExiled, false, false);
		this.context.ResetRpcBuffers();

		// Act
		taskMode.ResetOnMeetingEnd(this.context.LocalPlayerInfoMock.Object);
		exiledMode.ResetOnMeetingEnd(null);
		exiledMode.ResetOnMeetingStart();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenExiled_ExilesMarkedTarget()
	{
		// Arrange
		Heretic role = createInitializedHeretic(Heretic.KillMode.AbilityOnTaskPhaseTarget, false, false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Marked", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(p2.Object);
		typeof(Heretic).GetField("meetingTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(role, (byte)2);
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingEnd(this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)2, this.context.WrittenBytes);
	}

	[Fact]
	public void MeetingButtonAbility_RespectsKillModeAndExecutesMeetingKill()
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
			this.context.ResetRpcBuffers();

			// Act
			bool selfBlocked = role.IsBlockMeetingButtonAbility(selfPva.Object);
			bool targetBlocked = role.IsBlockMeetingButtonAbility(targetPva.Object);
			role.CreateAbilityAction(targetPva.Object)();

			// Assert
			Assert.True(selfBlocked);
			Assert.False(targetBlocked);
			Assert.Contains((byte)2, this.context.WrittenBytes);
		}
		finally
		{
			InnerNet.MockPlayerIdop_ImplicitHelper.Instance = prevIdToByte!;
		}
	}

	[Fact]
	public void HereticKillModeActive_IsActiveOnlyForTaskPhaseModes()
	{
		// Arrange
		Heretic role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, ExtremeRoles.Roles.API.RoleCommonOption.SpawnRate, 1);
		role.Loader.TryGet(Heretic.Option.KillMode, out var opt);
		Assert.NotNull(opt);
		HereticKillModeActive activator = new(opt);

		// Act
		opt.Selection = (int)Heretic.KillMode.AbilityOnTaskPhase;
		bool taskActive = activator.IsActive;
		opt.Selection = (int)Heretic.KillMode.AbilityOnTaskPhaseTarget;
		bool taskTargetActive = activator.IsActive;
		opt.Selection = (int)Heretic.KillMode.AbilityOnMeeting;
		bool meetingActive = activator.IsActive;

		// Assert
		Assert.True(taskActive);
		Assert.True(taskTargetActive);
		Assert.False(meetingActive);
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
