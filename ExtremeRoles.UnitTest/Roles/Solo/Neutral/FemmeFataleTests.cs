using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Ability;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral;
using ExtremeRoles.Roles.Solo.Neutral.FemmeFatale;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class FemmeFataleTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockSoundManagerget_InstanceHelper? previousSoundManagerHelper;
	private readonly MockDestroyableSingletonget_InstanceHelper<MeetingHud>? previousDestroyableMeetingHelper;
	private readonly MockDestroyableSingletonget_InstanceHelper<ExileController>? previousDestroyableExileHelper;

	public FemmeFataleTests()
	{
		this.previousSoundManagerHelper = MockSoundManagerget_InstanceHelper.Instance;
		this.previousDestroyableMeetingHelper = MockDestroyableSingletonget_InstanceHelper<MeetingHud>.Instance;
		this.previousDestroyableExileHelper = MockDestroyableSingletonget_InstanceHelper<ExileController>.Instance;
		this.context = new RoleTestContext();
		try
		{
			MockSetupHelper.SetupPlayerVoteAreaMocks();
			this.context.EnsureShipState();
			this.context.AddCachedAudio(Sound.Type.GuardianAngleGuard);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);

			Mock<MockDestroyableSingletonget_InstanceHelper<MeetingHud>> mockDestroyableMeetingHelper = new();
			mockDestroyableMeetingHelper.Setup(x => x.Invoke()).Returns((MeetingHud)null!);
			MockDestroyableSingletonget_InstanceHelper<MeetingHud>.Instance = mockDestroyableMeetingHelper.Object;

			Mock<MockDestroyableSingletonget_InstanceHelper<ExileController>> mockDestroyableExileHelper = new();
			mockDestroyableExileHelper.Setup(x => x.Invoke()).Returns((ExileController)null!);
			MockDestroyableSingletonget_InstanceHelper<ExileController>.Instance = mockDestroyableExileHelper.Object;

			Mock<SoundManager> mockSoundManager = new(IntPtr.Zero);
			Mock<MockSoundManagerget_InstanceHelper> mockSoundInstanceHelper = new();
			mockSoundInstanceHelper.Setup(x => x.Invoke()).Returns(mockSoundManager.Object);
			MockSoundManagerget_InstanceHelper.Instance = mockSoundInstanceHelper.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockSoundManagerget_InstanceHelper.Instance = this.previousSoundManagerHelper!;
		MockDestroyableSingletonget_InstanceHelper<MeetingHud>.Instance = this.previousDestroyableMeetingHelper!;
		MockDestroyableSingletonget_InstanceHelper<ExileController>.Instance = this.previousDestroyableExileHelper!;
		this.context.Dispose();
	}

	private static void initializeRole(SingleRoleBase role, byte playerId)
	{
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[playerId] = role;
	}

	private Mock<NetworkedPlayerInfo> setupLivingPlayer(byte playerId)
	{
		var (mockControl, mockInfo) = RoleTestContext.CreatePlayerMock(
			playerId, $"P{playerId}", Vector3.zero, false, false);

		Mock<RoleBehaviour> mockRoleBehaviour = new(IntPtr.Zero);
		mockRoleBehaviour.SetupGet(r => r.Role).Returns(RoleTypes.Scientist);
		mockInfo.SetupGet(p => p.Role).Returns(mockRoleBehaviour.Object);

		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, mockInfo.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, mockControl.Object);
		PlayerCache.AddPlayerControl(mockControl.Object);

		return mockInfo;
	}

	private static FemmeFataleRole createInitializedFemme(byte femmePlayerId)
	{
		FemmeFataleRole femme = new();
		initializeRole(femme, femmePlayerId);
		return femme;
	}

	private static PlayerControl createMockPlayerControl(byte playerId)
	{
		var (playerMock, _) = RoleTestContext.CreatePlayerMock(playerId, $"P{playerId}", Vector3.zero, false, false);
		return playerMock.Object;
	}

	private static void setAbilityTarget(FemmeFataleRole femme, PlayerControl target)
	{
		typeof(FemmeFataleRole)
			.GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(femme, target);
	}

	[Fact]
	public void JoseRole_PreservesCrewmateTeam()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);

		// Act
		JoseRole crewJose = new(2, 1, femme, crewRole);

		// Assert
		Assert.Equal(ExtremeRoleType.Crewmate, crewJose.Core.Team);
	}

	[Fact]
	public void JoseRole_PreservesImpostorTeam()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialImpostor impRole = new();
		initializeRole(impRole, 3);

		// Act
		JoseRole impJose = new(3, 1, femme, impRole);

		// Assert
		Assert.Equal(ExtremeRoleType.Impostor, impJose.Core.Team);
	}

	[Fact]
	public void JoseRole_PreservesNeutralTeam()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		Jester neutralRole = new();
		initializeRole(neutralRole, 4);

		// Act
		JoseRole neutralJose = new(4, 1, femme, neutralRole);

		// Assert
		Assert.Equal(ExtremeRoleType.Neutral, neutralJose.Core.Team);
	}

	[Fact]
	public void JoseStatusModel_BeforeTimerExpires_DoesNotExplode()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		JoseStatusModel statusModel = new(2, 1, femme);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		// Act
		bool explode = statusModel.UpdateTimer(40f);

		// Assert
		Assert.False(explode);
	}

	[Fact]
	public void JoseStatusModel_OnKill_ResetsTimer()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		JoseStatusModel statusModel = new(2, 1, femme);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		statusModel.UpdateTimer(40f);

		// Act
		statusModel.OnKill();
		bool explode = statusModel.UpdateTimer(40f);

		// Assert
		Assert.False(explode);
	}

	[Fact]
	public void JoseStatusModel_OnMeetingStart_ResetsTimer()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		JoseStatusModel statusModel = new(2, 1, femme);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		statusModel.UpdateTimer(40f);

		// Act
		statusModel.OnMeetingStart();
		bool explode = statusModel.UpdateTimer(40f);

		// Assert
		Assert.False(explode);
	}

	[Fact]
	public void JoseStatusModel_OnMeetingEnd_ResetsTimer()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		JoseStatusModel statusModel = new(2, 1, femme);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		statusModel.UpdateTimer(40f);

		// Act
		statusModel.OnMeetingEnd();
		bool explode = statusModel.UpdateTimer(40f);

		// Assert
		Assert.False(explode);
	}

	[Fact]
	public void JoseStatusModel_WhenTimerExpires_ExplodesOnce()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		JoseStatusModel statusModel = new(2, 1, femme);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		// Act
		bool firstExplode = statusModel.UpdateTimer(50f);
		bool secondExplode = statusModel.UpdateTimer(100f);

		// Assert
		Assert.True(firstExplode);
		Assert.False(secondExplode);
	}

	[Fact]
	public void UseAbility_SendsAddCandidateRpcAndAddsTag()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		setupLivingPlayer(2);
		femme.IsAbilityUse();
		this.context.ResetRpcBuffers();

		// Act
		bool used = femme.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)FemmeFataleRole.RpcOps.AddCandidate, this.context.WrittenBytes[0]);
		Assert.Equal((byte)1, this.context.WrittenBytes[1]);
		Assert.Equal((byte)2, this.context.WrittenBytes[2]);
		Assert.NotEqual(
			femme.GetRolePlayerNameTag(crewRole, 3),
			femme.GetRolePlayerNameTag(crewRole, 2));
	}

	[Fact]
	public void ResetModifier_ClearsSpecialVotes()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		femme.SetTargetVote(3);
		VoteInfoCollector collector = new();

		// Act
		femme.ResetModifier();
		List<VoteInfo> resetVotes = [.. femme.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object)];

		// Assert
		Assert.Empty(resetVotes);
	}

	[Fact]
	public void SpecialVote_JoseCandidateCountsAsLivingJose()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		setupLivingPlayer(2);
		femme.AddJoseCandidate(2);
		femme.SetTargetVote(3);
		VoteInfoCollector collector = new();

		// Act
		List<VoteInfo> votes = [.. femme.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object)];

		// Assert
		Assert.Single(votes);
		Assert.Equal(3, votes[0].TargetId);
		Assert.Equal(1, votes[0].Count);
	}

	[Fact]
	public void KillDefense_SacrificesLivingJoseAndSendsCoverDeadRpc()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		femme.AddJosePlayer(2);
		setupLivingPlayer(2);
		IKilledFrom killedFrom = (IKilledFrom)femme.AbilityClass!;
		this.context.ResetRpcBuffers();

		// Act
		bool killable = killedFrom.TryKilledFrom(this.context.LocalPlayerMock.Object, createMockPlayerControl(3));

		// Assert
		Assert.False(killable);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)FemmeFataleRole.RpcOps.CoverDead, this.context.WrittenBytes[0]);
		Assert.Equal((byte)3, this.context.WrittenBytes[1]);
		Assert.Equal((byte)1, this.context.WrittenBytes[2]);
		Assert.Equal((byte)2, this.context.WrittenBytes[3]);
	}

	[Fact]
	public void KillDefense_JoseCandidateSacrifice_WhenOptionOn_BlocksKillAndSendsRpc()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		setupLivingPlayer(2);
		femme.AddJoseCandidate(2);
		IKilledFrom killedFrom = (IKilledFrom)femme.AbilityClass!;
		this.context.ResetRpcBuffers();

		// Act
		bool killable = killedFrom.TryKilledFrom(this.context.LocalPlayerMock.Object, createMockPlayerControl(3));

		// Assert
		Assert.False(killable);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)FemmeFataleRole.RpcOps.CoverDead, this.context.WrittenBytes[0]);
		Assert.Equal((byte)2, this.context.WrittenBytes[3]);
	}

	[Fact]
	public void KillDefense_WhenKillDefenseOptionOff_AllowsKillWithoutRpc()
	{
		// Arrange
		FemmeFataleRole femme = new();
		femme.CreateRoleAllOption();
		this.context.SetOptionSelection(femme.Loader, FemmeFataleRole.FemmeFataleOption.KillDefense, 0);
		femme.Initialize();
		ExtremeRoleManager.GameRole[1] = femme;
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		setupLivingPlayer(2);
		femme.AddJoseCandidate(2);
		IKilledFrom killedFrom = (IKilledFrom)femme.AbilityClass!;
		this.context.ResetRpcBuffers();

		// Act
		bool killable = killedFrom.TryKilledFrom(this.context.LocalPlayerMock.Object, createMockPlayerControl(3));

		// Assert
		Assert.True(killable);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void CandidatePromotion_BeforeConfiguredMeetingCount_DoesNotPromote()
	{
		// Arrange
		FemmeFataleRole femme = createFemmeWithPromoteCount(2);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		setupLivingPlayer(2);
		setAbilityTarget(femme, createMockPlayerControl(2));
		femme.UseAbility();

		// Act
		femme.ResetOnMeetingEnd();

		// Assert
		Assert.IsNotType<JoseRole>(ExtremeRoleManager.GameRole[2]);
	}

	[Fact]
	public void CandidatePromotion_AtConfiguredMeetingCount_PromotesToJoseRole()
	{
		// Arrange
		FemmeFataleRole femme = createFemmeWithPromoteCount(2);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		setupLivingPlayer(2);
		setAbilityTarget(femme, createMockPlayerControl(2));
		femme.UseAbility();
		femme.ResetOnMeetingEnd();

		// Act
		femme.ResetOnMeetingEnd();

		// Assert
		Assert.IsType<JoseRole>(ExtremeRoleManager.GameRole[2]);
	}

	[Fact]
	public void CandidatePromotion_DeadCandidateIsAlsoPromoted()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		Mock<NetworkedPlayerInfo> mockInfo = setupLivingPlayer(2);
		setAbilityTarget(femme, createMockPlayerControl(2));
		femme.UseAbility();
		mockInfo.SetupGet(p => p.IsDead).Returns(true);

		// Act
		femme.ResetOnMeetingEnd();

		// Assert
		Assert.IsType<JoseRole>(ExtremeRoleManager.GameRole[2]);
	}

	[Fact]
	public void KillCoolBoost_JoseCandidateKillReducesCool()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		setupLivingPlayer(2);
		femme.AddJoseCandidate(2);
		this.context.LocalPlayerMock.Object.killTimer = 40.0f;

		// Act
		femme.HookMurderPlayer(createMockPlayerControl(2), createMockPlayerControl(3));

		// Assert
		Assert.Equal(40.0f * 0.6f, this.context.LocalPlayerMock.Object.killTimer, 3);
	}

	[Fact]
	public void KillCoolBoost_NeitherJoseNorCandidate_DoesNothing()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		this.context.LocalPlayerMock.Object.killTimer = 40.0f;

		// Act
		femme.HookMurderPlayer(createMockPlayerControl(2), createMockPlayerControl(3));

		// Assert
		Assert.Equal(40.0f, this.context.LocalPlayerMock.Object.killTimer, 3);
	}

	[Fact]
	public void JoseRole_RemoveJose_RevertsRole()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialCrew crewRole = new();
		JoseRole jose = new(2, 1, femme, crewRole);
		jose.CanHasAnotherRole = true;
		jose.SetAnotherRole(crewRole);
		ExtremeRoleManager.GameRole[2] = jose;

		// Act
		JoseRole.RemoveJose(2);

		// Assert
		Assert.Equal(crewRole, ExtremeRoleManager.GameRole[2]);
	}

	[Fact]
	public void HandleRpc_AddCandidate_AddsTagForCandidate()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		SpecialCrew crewRole = new();
		initializeRole(crewRole, 2);
		setupLivingPlayer(2);
		Mock<MessageReader> addCandReaderMock = new();
		addCandReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)FemmeFataleRole.RpcOps.AddCandidate)
			.Returns((byte)1)
			.Returns((byte)2);
		MessageReader addCandReader = addCandReaderMock.Object;

		// Act
		FemmeFataleRole.HandleRpc(ref addCandReader);

		// Assert
		Assert.Contains("♡", femme.GetRolePlayerNameTag(crewRole, 2));
	}

	[Fact]
	public void HandleRpc_SpecialVote_SetsTargetVote()
	{
		// Arrange
		FemmeFataleRole femme = createInitializedFemme(1);
		setupLivingPlayer(2);
		femme.AddJosePlayer(2);
		Mock<MessageReader> voteReaderMock = new();
		voteReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)FemmeFataleRole.RpcOps.SpecialVote)
			.Returns((byte)1)
			.Returns((byte)3);
		MessageReader voteReader = voteReaderMock.Object;

		// Act
		FemmeFataleRole.HandleRpc(ref voteReader);

		// Assert
		NetworkedPlayerInfo rolePlayerInfo = this.context.LocalPlayerInfoMock.Object;
		List<VoteInfo> votes = [.. femme.GetModdedVoteInfo(new VoteInfoCollector(), rolePlayerInfo)];
		Assert.Single(votes);
		Assert.Equal(3, votes[0].TargetId);
	}

	[Fact]
	public void HandleRpc_CoverDead_PlaysGuardSoundForLocalFemme()
	{
		// Arrange
		Mock<SoundManager> soundMock = new(IntPtr.Zero);
		Mock<MockSoundManagerget_InstanceHelper> soundHelper = new();
		soundHelper.Setup(x => x.Invoke()).Returns(soundMock.Object);
		MockSoundManagerget_InstanceHelper.Instance = soundHelper.Object;
		var prevSfx = MockConstantsShouldPlaySfxHelper.Instance;
		Mock<MockConstantsShouldPlaySfxHelper> sfxHelper = new();
		sfxHelper.Setup(x => x.Invoke()).Returns(true);
		MockConstantsShouldPlaySfxHelper.Instance = sfxHelper.Object;
		Mock<MessageReader> coverReaderMock = new();
		coverReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)FemmeFataleRole.RpcOps.CoverDead)
			.Returns((byte)3)
			.Returns((byte)1)
			.Returns((byte)2);
		MessageReader coverReader = coverReaderMock.Object;
		try
		{
			// Act
			FemmeFataleRole.HandleRpc(ref coverReader);

			// Assert
			soundMock.Verify(s => s.PlaySound(It.IsAny<AudioClip>(), false, 0.6f), Times.Once);
		}
		finally
		{
			MockConstantsShouldPlaySfxHelper.Instance = prevSfx!;
		}
	}

	[Fact]
	public void UseAbility_WhenNoTargetSet_ReturnsFalse()
	{
		// Arrange
		FemmeFataleRole self = createInitializedFemme(1);

		// Act
		bool nullTargetUse = self.UseAbility();

		// Assert
		Assert.False(nullTargetUse);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenUninitialized_ReturnsTrue()
	{
		// Arrange
		FemmeFataleRole uninit = new();
		PlayerVoteArea dummyArea = new Mock<PlayerVoteArea>(IntPtr.Zero).Object;

		// Act
		bool uninitBlocked = uninit.IsBlockMeetingButtonAbility(dummyArea);

		// Assert
		Assert.True(uninitBlocked);
	}

	[Fact]
	public void GetModdedVoteInfo_WhenUninitialized_ReturnsEmpty()
	{
		// Arrange
		FemmeFataleRole uninit = new();

		// Act
		List<VoteInfo> uninitVotes = [.. uninit.GetModdedVoteInfo(new VoteInfoCollector(), this.context.LocalPlayerInfoMock.Object)];

		// Assert
		Assert.Empty(uninitVotes);
	}

	[Fact]
	public void IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		FemmeFataleRole self = createInitializedFemme(1);
		self.SetControlId(1);

		// Act
		bool same = self.IsSameTeam(self);

		// Assert
		Assert.True(same);
	}

	[Fact]
	public void IsSameTeam_WhenDifferentControlId_ReturnsFalse()
	{
		// Arrange
		FemmeFataleRole self = createInitializedFemme(1);
		self.SetControlId(1);
		FemmeFataleRole other = createInitializedFemme(2);
		other.SetControlId(2);

		// Act
		bool diff = self.IsSameTeam(other);

		// Assert
		Assert.False(diff);
	}

	private FemmeFataleRole createFemmeWithPromoteCount(int count)
	{
		FemmeFataleRole femme = new();
		femme.CreateRoleAllOption();
		this.context.SetOptionSelection(
			femme.Loader, FemmeFataleRole.FemmeFataleOption.JoseCandidatePromoteMeetingCount, count - 1);
		femme.Initialize();
		ExtremeRoleManager.GameRole[1] = femme;
		return femme;
	}
}
