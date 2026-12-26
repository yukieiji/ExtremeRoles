using System.Reflection;

using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.GameMode.Option.ShipGlobal;
using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.GameEnd;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SpecialWinChecker;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Combination.HeroAcademia;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Liberal;
using ExtremeRoles.Roles.Solo.Neutral;
using ExtremeRoles.Roles.Solo.Neutral.Jackal;
using ExtremeRoles.Roles.Solo.Neutral.Madmate;
using ExtremeRoles.Roles.Solo.Neutral.Yandere;
using ExtremeRoles.UnitTest.Roles;

#nullable enable

namespace ExtremeRoles.UnitTest.Module.GameEnd;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class PlayerStatisticsTests : IDisposable
{
	private readonly RoleTestContext context;

	private sealed class DummyRole : SingleRoleBase
	{
		public DummyRole(RoleCore core)
			: base(new RoleArgs(core, RoleProp.None))
		{
		}

		protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
		{
		}

		protected override void RoleSpecificInit()
		{
		}
	}

	public PlayerStatisticsTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void NeutralSeparateTeamContainer_AddSameTeamTwice_AccumulatesCount()
	{
		// Arrange
		NeutralSeparateTeamContainer container = new();
		var key = new NeutralSeparateTeamContainer.NeutralTeam(NeutralSeparateTeam.Jackal, 1);

		// Act
		container.Add(NeutralSeparateTeam.Jackal, 1);
		container.Add(NeutralSeparateTeam.Jackal, 1);
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> teams = container.Team;
		bool hasKey = teams.TryGetValue(key, out int count);

		// Assert
		Assert.Single(teams);
		Assert.True(hasKey);
		Assert.Equal(2, count);
	}

	[Fact]
	public void NeutralSeparateTeamContainer_Clear_RemovesAllTeams()
	{
		// Arrange
		NeutralSeparateTeamContainer container = new();
		container.Add(NeutralSeparateTeam.Jackal, 1);
		container.AddSubTeam(NeutralSeparateTeam.Queen, NeutralSeparateTeam.QueenSub, 2);

		// Act
		container.Clear();
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> teams = container.Team;

		// Assert
		Assert.Empty(teams);
	}

	[Fact]
	public void NeutralSeparateTeamContainer_AddMultipleDifferentTeams_WorksCorrectly()
	{
		// Arrange
		NeutralSeparateTeamContainer container = new();
		var jackalKey = new NeutralSeparateTeamContainer.NeutralTeam(NeutralSeparateTeam.Jackal, 1);
		var loverKey = new NeutralSeparateTeamContainer.NeutralTeam(NeutralSeparateTeam.Lover, 2);

		// Act
		container.Add(NeutralSeparateTeam.Jackal, 1);
		container.Add(NeutralSeparateTeam.Lover, 2);
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> teams = container.Team;
		bool hasJackal = teams.TryGetValue(jackalKey, out int jackalCount);
		bool hasLover = teams.TryGetValue(loverKey, out int loverCount);

		// Assert
		Assert.Equal(2, teams.Count);
		Assert.True(hasJackal);
		Assert.Equal(1, jackalCount);
		Assert.True(hasLover);
		Assert.Equal(1, loverCount);
	}

	[Fact]
	public void NeutralSeparateTeamContainer_AddSubTeam_WhenMainNotPresent_AppearsInTeam()
	{
		// Arrange
		NeutralSeparateTeamContainer container = new();
		var subKey = new NeutralSeparateTeamContainer.NeutralTeam(NeutralSeparateTeam.JackalSub, 1);

		// Act
		container.AddSubTeam(NeutralSeparateTeam.Jackal, NeutralSeparateTeam.JackalSub, 1);
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> teams = container.Team;
		bool hasSub = teams.TryGetValue(subKey, out int subCount);

		// Assert
		Assert.Single(teams);
		Assert.True(hasSub);
		Assert.Equal(1, subCount);
	}

	[Fact]
	public void NeutralSeparateTeamBuilder_Add_AddsTeamCorrectly()
	{
		// Arrange
		NeutralSeparateTeamBuilder builder = new();
		JackalRole jackal = new();
		var key = new NeutralSeparateTeamContainer.NeutralTeam(NeutralSeparateTeam.Jackal, 5);

		// Act
		builder.Add(jackal, ExtremeRoleId.Jackal, 5);
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> teams = builder.Team;
		bool hasKey = teams.TryGetValue(key, out int count);

		// Assert
		Assert.Single(teams);
		Assert.True(hasKey);
		Assert.Equal(1, count);
	}

	[Fact]
	public void Update_IgnoresNullDisconnectedAndUnassignedPlayers()
	{
		// Arrange
		(_, Mock<NetworkedPlayerInfo> disconnected) = RoleTestContext.CreatePlayerMock(2, "Disc", Vector3.zero, false, true);
		(_, Mock<NetworkedPlayerInfo> unassigned) = RoleTestContext.CreatePlayerMock(3, "NoRole", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(null!, disconnected.Object, unassigned.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();
		IReadOnlyDictionary<int, IWinChecker> specialCheckers = statistics.SpecialWinCheckRoleAlive;
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> neutralTeams = statistics.SeparatedNeutralAlive;

		// Assert
		Assert.Equal(0, statistics.TotalAlive);
		Assert.Equal(0, statistics.AllTeamCrewmate);
		Assert.Equal(0, statistics.TeamCrewmateAlive);
		Assert.Equal(0, statistics.TeamImpostorAlive);
		Assert.Equal(0, statistics.TeamNeutralAlive);
		Assert.Equal(0, statistics.TeamLiberalAlive);
		Assert.Equal(0, statistics.LiberalMilitantAlive);
		Assert.Equal(0, statistics.AssassinAlive);
		Assert.False(statistics.LeaderIsBlockKill);
		Assert.Empty(specialCheckers);
		Assert.Empty(neutralTeams);
	}

	[Fact]
	public void Update_CountsAliveAndDeadCrewmatesCorrectly()
	{
		// Arrange
		(_, Mock<NetworkedPlayerInfo> aliveCrew) = RoleTestContext.CreatePlayerMock(1, "AliveCrew", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> deadCrew) = RoleTestContext.CreatePlayerMock(2, "DeadCrew", Vector3.zero, true, false);
		ExtremeRoleManager.GameRole[1] = new SpecialCrew();
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(aliveCrew.Object, deadCrew.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(2, statistics.AllTeamCrewmate);
		Assert.Equal(1, statistics.TeamCrewmateAlive);
		Assert.Equal(1, statistics.TotalAlive);
	}

	[Theory]
	[InlineData(true, 0, 0)]
	[InlineData(false, 1, 1)]
	public void Update_MadmateIsDontCountAliveCrew_ControlsCounting(
		bool isDontCountAliveCrew,
		int expectedTotalAlive,
		int expectedNeutralAlive)
	{
		// Arrange
		setSameNeutralSameWin(false);
		MadmateRole madmate = createMadmate(isDontCountAliveCrew);
		(_, Mock<NetworkedPlayerInfo> madmateInfo) = RoleTestContext.CreatePlayerMock(1, "Madmate", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = madmate;
		this.context.SetupGameData(madmateInfo.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(expectedTotalAlive, statistics.TotalAlive);
		Assert.Equal(expectedNeutralAlive, statistics.TeamNeutralAlive);
	}

	[Fact]
	public void Update_RoleWithMadmateIdButDifferentType_CountsAsAlive()
	{
		// Arrange
		setSameNeutralSameWin(false);
		DummyRole fakeMadmate = new(RoleCore.BuildNeutral(ExtremeRoleId.Madmate, Color.white));
		(_, Mock<NetworkedPlayerInfo> playerInfo) = RoleTestContext.CreatePlayerMock(1, "FakeMadmate", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = fakeMadmate;
		this.context.SetupGameData(playerInfo.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(1, statistics.TotalAlive);
		Assert.Equal(1, statistics.TeamNeutralAlive);
	}

	[Theory]
	[InlineData(true, true, 0)]
	[InlineData(false, true, 1)]
	[InlineData(true, false, 1)]
	public void Update_AssassinAlive_CountsWhenKillBlockedOrNeutralKillBlocked(
		bool canKilled,
		bool canKilledFromNeutral,
		int expectedAssassinAlive)
	{
		// Arrange
		Assassin assassin = createAssassin(canKilled, canKilledFromNeutral);
		(_, Mock<NetworkedPlayerInfo> assassinInfo) = RoleTestContext.CreatePlayerMock(1, "Assassin", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = assassin;
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		this.context.SetupGameData(assassinInfo.Object, impInfo.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(2, statistics.TotalAlive);
		Assert.Equal(2, statistics.TeamImpostorAlive);
		Assert.Equal(expectedAssassinAlive, statistics.AssassinAlive);
	}

	[Fact]
	public void Update_AssassinWithoutStatus_DoesNotCountAsAssassinAlive()
	{
		// Arrange
		Assassin assassin = new();
		(_, Mock<NetworkedPlayerInfo> assassinInfo) = RoleTestContext.CreatePlayerMock(1, "Assassin", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = assassin;
		this.context.SetupGameData(assassinInfo.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(1, statistics.TotalAlive);
		Assert.Equal(1, statistics.TeamImpostorAlive);
		Assert.Equal(0, statistics.AssassinAlive);
	}

	[Fact]
	public void Update_RoleWithAssassinIdButDifferentType_DoesNotCountAsAssassinAlive()
	{
		// Arrange
		DummyRole fakeAssassin = new(RoleCore.BuildImpostor(ExtremeRoleId.Assassin));
		(_, Mock<NetworkedPlayerInfo> playerInfo) = RoleTestContext.CreatePlayerMock(1, "FakeAssassin", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = fakeAssassin;
		this.context.SetupGameData(playerInfo.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(1, statistics.TotalAlive);
		Assert.Equal(1, statistics.TeamImpostorAlive);
		Assert.Equal(0, statistics.AssassinAlive);
	}

	[Fact]
	public void Update_DeadAssassin_DoesNotCountAsAssassinAlive()
	{
		// Arrange
		Assassin assassin = createAssassin(false, false);
		(_, Mock<NetworkedPlayerInfo> assassinInfo) = RoleTestContext.CreatePlayerMock(1, "DeadAssassin", Vector3.zero, true, false);
		ExtremeRoleManager.GameRole[1] = assassin;
		this.context.SetupGameData(assassinInfo.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(0, statistics.TotalAlive);
		Assert.Equal(0, statistics.TeamImpostorAlive);
		Assert.Equal(0, statistics.AssassinAlive);
	}

	[Theory]
	[InlineData(false, 42)]
	[InlineData(true, PlayerStatistics.SameNeutralGameControlId)]
	public void Update_Neutral_UsesConfiguredGameControlIdWhileKeepingOriginalForSpecialWinCheck(
		bool isSameNeutralSameWin,
		int expectedNeutralControlId)
	{
		// Arrange
		const int originalControlId = 42;
		setSameNeutralSameWin(isSameNeutralSameWin);
		Hatter hatter = new();
		hatter.SetControlId(originalControlId);
		Alice alice = new();
		alice.SetControlId(originalControlId);
		(_, Mock<NetworkedPlayerInfo> hatterInfo) = RoleTestContext.CreatePlayerMock(1, "Hatter", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> aliceInfo) = RoleTestContext.CreatePlayerMock(2, "Alice", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = hatter;
		ExtremeRoleManager.GameRole[2] = alice;
		this.context.SetupGameData(hatterInfo.Object, aliceInfo.Object);
		PlayerStatistics statistics = new();
		var expectedKey = new NeutralSeparateTeamContainer.NeutralTeam(NeutralSeparateTeam.Alice, expectedNeutralControlId);

		// Act
		statistics.Update();
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> neutralTeams = statistics.SeparatedNeutralAlive;
		IReadOnlyDictionary<int, IWinChecker> specialCheckers = statistics.SpecialWinCheckRoleAlive;
		bool hasExpectedNeutral = neutralTeams.TryGetValue(expectedKey, out int aliceCount);
		bool hasOriginalSpecialChecker = specialCheckers.TryGetValue(originalControlId, out IWinChecker? hatterChecker);

		// Assert
		Assert.Equal(2, statistics.TotalAlive);
		Assert.Equal(2, statistics.TeamNeutralAlive);
		Assert.Single(neutralTeams);
		Assert.True(hasExpectedNeutral);
		Assert.Equal(1, aliceCount);
		Assert.True(hasOriginalSpecialChecker);
		Assert.IsType<HatterWinChecker>(hatterChecker);
	}

	[Theory]
	[InlineData(false, true, true, 1)]
	[InlineData(true, true, false, 2)]
	[InlineData(false, false, true, 1)]
	[InlineData(true, false, false, 1)]
	public void Update_LiberalLeaderAndMilitant_TracksLeaderBlockKillAndMilitantAlive(
		bool canKilledLeader,
		bool canKillLeader,
		bool expectedLeaderIsBlockKill,
		int expectedMilitantAlive)
	{
		// Arrange
		Leader leader = createLeader(canKilledLeader, canKillLeader, false);
		SpecialMilitant militant = new();
		SpecialDove dove = new();
		(_, Mock<NetworkedPlayerInfo> leaderInfo) = RoleTestContext.CreatePlayerMock(1, "Leader", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> militantInfo) = RoleTestContext.CreatePlayerMock(2, "Militant", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> doveInfo) = RoleTestContext.CreatePlayerMock(3, "Dove", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = leader;
		ExtremeRoleManager.GameRole[2] = militant;
		ExtremeRoleManager.GameRole[3] = dove;
		this.context.SetupGameData(leaderInfo.Object, militantInfo.Object, doveInfo.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(3, statistics.TotalAlive);
		Assert.Equal(3, statistics.TeamLiberalAlive);
		Assert.Equal(expectedLeaderIsBlockKill, statistics.LeaderIsBlockKill);
		Assert.Equal(expectedMilitantAlive, statistics.LiberalMilitantAlive);
	}

	[Fact]
	public void Update_DeadLeaderWithAliveMilitant_LeavesLeaderIsBlockKillFalse()
	{
		// Arrange
		Leader leader = createLeader(false, true, false);
		SpecialMilitant militant = new();
		(_, Mock<NetworkedPlayerInfo> deadLeaderInfo) = RoleTestContext.CreatePlayerMock(1, "DeadLeader", Vector3.zero, true, false);
		(_, Mock<NetworkedPlayerInfo> militantInfo) = RoleTestContext.CreatePlayerMock(2, "Militant", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = leader;
		ExtremeRoleManager.GameRole[2] = militant;
		this.context.SetupGameData(deadLeaderInfo.Object, militantInfo.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();

		// Assert
		Assert.Equal(1, statistics.TotalAlive);
		Assert.Equal(1, statistics.TeamLiberalAlive);
		Assert.Equal(1, statistics.LiberalMilitantAlive);
		Assert.False(statistics.LeaderIsBlockKill);
	}

	[Fact]
	public void Update_SpecialWinCheckRoles_RegistersAllCheckersAndAppendsSameControlId()
	{
		// Arrange
		setSameNeutralSameWin(false);

		Lover lover1 = new();
		lover1.SetControlId(10);
		Lover lover2 = new();
		lover2.SetControlId(10);
		Vigilante vigilante = new();
		vigilante.SetControlId(11);
		Delinquent delinquent = new();
		delinquent.SetControlId(12);
		YandereRole yandere = new();
		yandere.SetControlId(13);
		Hatter hatter = new();
		hatter.SetControlId(14);
		Monika monika = new();
		monika.SetControlId(15);
		Mastermind mastermind = new();
		mastermind.SetControlId(16);

		(_, Mock<NetworkedPlayerInfo> p1) = RoleTestContext.CreatePlayerMock(1, "L1", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p2) = RoleTestContext.CreatePlayerMock(2, "L2", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p3) = RoleTestContext.CreatePlayerMock(3, "Vig", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p4) = RoleTestContext.CreatePlayerMock(4, "Del", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p5) = RoleTestContext.CreatePlayerMock(5, "Yan", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p6) = RoleTestContext.CreatePlayerMock(6, "Hat", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p7) = RoleTestContext.CreatePlayerMock(7, "Mon", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p8) = RoleTestContext.CreatePlayerMock(8, "Mas", Vector3.zero, false, false);

		ExtremeRoleManager.GameRole[1] = lover1;
		ExtremeRoleManager.GameRole[2] = lover2;
		ExtremeRoleManager.GameRole[3] = vigilante;
		ExtremeRoleManager.GameRole[4] = delinquent;
		ExtremeRoleManager.GameRole[5] = yandere;
		ExtremeRoleManager.GameRole[6] = hatter;
		ExtremeRoleManager.GameRole[7] = monika;
		ExtremeRoleManager.GameRole[8] = mastermind;

		this.context.SetupGameData(
			p1.Object, p2.Object, p3.Object, p4.Object,
			p5.Object, p6.Object, p7.Object, p8.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();
		IReadOnlyDictionary<int, IWinChecker> checkers = statistics.SpecialWinCheckRoleAlive;

		// Assert
		Assert.Equal(7, checkers.Count);
		Assert.IsType<LoverWinChecker>(checkers[10]);
		Assert.IsType<VigilanteWinChecker>(checkers[11]);
		Assert.IsType<KidsWinChecker>(checkers[12]);
		Assert.IsType<YandereWinChecker>(checkers[13]);
		Assert.IsType<HatterWinChecker>(checkers[14]);
		Assert.IsType<MonikaAliveWinChecker>(checkers[15]);
		Assert.IsType<MastermindWinChecker>(checkers[16]);

		FieldInfo aliveLoverField = typeof(LoverWinChecker).GetField("aliveLover", BindingFlags.NonPublic | BindingFlags.Instance)!;
		var aliveLovers = (List<byte>)aliveLoverField.GetValue(checkers[10])!;
		Assert.Equal([1, 2], aliveLovers);
	}

	[Fact]
	public void Update_UnknownTeamRole_IncrementsOnlyTotalAlive()
	{
		// Arrange
		var roleCore = new RoleCore(ExtremeRoleId.VanillaRole, ExtremeRoleType.Null, Color.white);
		DummyRole unknownTeamRole = new(roleCore);
		(_, Mock<NetworkedPlayerInfo> player) = RoleTestContext.CreatePlayerMock(1, "Unknown", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = unknownTeamRole;
		this.context.SetupGameData(player.Object);
		PlayerStatistics statistics = new();

		// Act
		statistics.Update();
		IReadOnlyDictionary<int, IWinChecker> specialCheckers = statistics.SpecialWinCheckRoleAlive;
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> neutralTeams = statistics.SeparatedNeutralAlive;

		// Assert
		Assert.Equal(1, statistics.TotalAlive);
		Assert.Equal(0, statistics.AllTeamCrewmate);
		Assert.Equal(0, statistics.TeamCrewmateAlive);
		Assert.Equal(0, statistics.TeamImpostorAlive);
		Assert.Equal(0, statistics.TeamNeutralAlive);
		Assert.Equal(0, statistics.TeamLiberalAlive);
		Assert.Equal(0, statistics.LiberalMilitantAlive);
		Assert.Equal(0, statistics.AssassinAlive);
		Assert.False(statistics.LeaderIsBlockKill);
		Assert.Empty(specialCheckers);
		Assert.Empty(neutralTeams);
	}

	[Fact]
	public void Update_CalledAgainWithEmptyPlayers_ResetsPreviousStatistics()
	{
		// Arrange
		setSameNeutralSameWin(false);
		Leader leader = createLeader(false, true, false);
		Hatter hatter = new();
		hatter.SetControlId(20);
		Alice alice = new();
		alice.SetControlId(21);
		Assassin assassin = createAssassin(false, true);
		(_, Mock<NetworkedPlayerInfo> p1) = RoleTestContext.CreatePlayerMock(1, "Crew", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p2) = RoleTestContext.CreatePlayerMock(2, "Assassin", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p3) = RoleTestContext.CreatePlayerMock(3, "Alice", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p4) = RoleTestContext.CreatePlayerMock(4, "Hatter", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p5) = RoleTestContext.CreatePlayerMock(5, "Leader", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p6) = RoleTestContext.CreatePlayerMock(6, "Militant", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = new SpecialCrew();
		ExtremeRoleManager.GameRole[2] = assassin;
		ExtremeRoleManager.GameRole[3] = alice;
		ExtremeRoleManager.GameRole[4] = hatter;
		ExtremeRoleManager.GameRole[5] = leader;
		ExtremeRoleManager.GameRole[6] = new SpecialMilitant();
		this.context.SetupGameData(p1.Object, p2.Object, p3.Object, p4.Object, p5.Object, p6.Object);
		PlayerStatistics statistics = new();
		statistics.Update();
		IReadOnlyDictionary<int, IWinChecker> beforeSpecialCheckers = statistics.SpecialWinCheckRoleAlive;
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> beforeNeutralTeams = statistics.SeparatedNeutralAlive;

		Assert.Equal(6, statistics.TotalAlive);
		Assert.Equal(1, statistics.AllTeamCrewmate);
		Assert.Equal(1, statistics.TeamCrewmateAlive);
		Assert.Equal(1, statistics.TeamImpostorAlive);
		Assert.Equal(2, statistics.TeamNeutralAlive);
		Assert.Equal(2, statistics.TeamLiberalAlive);
		Assert.Equal(1, statistics.LiberalMilitantAlive);
		Assert.Equal(1, statistics.AssassinAlive);
		Assert.True(statistics.LeaderIsBlockKill);
		Assert.NotEmpty(beforeSpecialCheckers);
		Assert.NotEmpty(beforeNeutralTeams);

		this.context.SetupGameData();

		// Act
		statistics.Update();
		IReadOnlyDictionary<int, IWinChecker> afterSpecialCheckers = statistics.SpecialWinCheckRoleAlive;
		IReadOnlyDictionary<NeutralSeparateTeamContainer.NeutralTeam, int> afterNeutralTeams = statistics.SeparatedNeutralAlive;

		// Assert
		Assert.Equal(0, statistics.TotalAlive);
		Assert.Equal(0, statistics.AllTeamCrewmate);
		Assert.Equal(0, statistics.TeamCrewmateAlive);
		Assert.Equal(0, statistics.TeamImpostorAlive);
		Assert.Equal(0, statistics.TeamNeutralAlive);
		Assert.Equal(0, statistics.TeamLiberalAlive);
		Assert.Equal(0, statistics.LiberalMilitantAlive);
		Assert.Equal(0, statistics.AssassinAlive);
		Assert.False(statistics.LeaderIsBlockKill);
		Assert.Empty(afterSpecialCheckers);
		Assert.Empty(afterNeutralTeams);
	}

	[Fact]
	public void ToString_WhenEmpty_ContainsZeroCounts()
	{
		// Arrange
		this.context.SetupGameData();
		PlayerStatistics statistics = new();
		statistics.Update();

		// Act
		string result = statistics.ToString();

		// Assert
		Assert.Contains("Total Player Alive : 0", result);
		Assert.Contains("Crewmate Alive : 0 / 0", result);
		Assert.Contains("CurrentAliveTeams:0", result);
	}

	[Fact]
	public void ToString_WhenPopulated_ContainsWinCheckerAndNeutralTeamDetails()
	{
		// Arrange
		setSameNeutralSameWin(false);
		Mastermind mastermind = new();
		mastermind.SetControlId(30);
		Alice alice = new();
		alice.SetControlId(31);
		(_, Mock<NetworkedPlayerInfo> p1) = RoleTestContext.CreatePlayerMock(1, "Mastermind", Vector3.zero, false, false);
		(_, Mock<NetworkedPlayerInfo> p2) = RoleTestContext.CreatePlayerMock(2, "Alice", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = mastermind;
		ExtremeRoleManager.GameRole[2] = alice;
		this.context.SetupGameData(p1.Object, p2.Object);
		PlayerStatistics statistics = new();
		statistics.Update();

		// Act
		string result = statistics.ToString();

		// Assert
		Assert.Contains("Total Player Alive : 2", result);
		Assert.Contains("Neutral Alive : 2", result);
		Assert.Contains("GameControlId:30 --- IsWin:True", result);
		Assert.Contains("Alice --- GameControlId:31 --- AliveNum: 1", result);
		Assert.Contains("CurrentAliveTeams:1", result);
	}

	private void setSameNeutralSameWin(bool isSameNeutralSameWin)
	{
		if (!OptionManager.Instance.TryGetCategory(
				OptionTab.GeneralTab,
				(int)ShipGlobalOptionCategory.NeutralWinOption,
				out OptionCategory? neutralWinCate) ||
			neutralWinCate is null)
		{
			throw new InvalidOperationException("NeutralWinOption category was not registered.");
		}
		this.context.SetOptionSelection(neutralWinCate, NeutralWinOption.IsSame, isSameNeutralSameWin ? 1 : 0);
		ExtremeGameModeManager.Instance.ShipOption.Load();
	}

	private MadmateRole createMadmate(bool isDontCountAliveCrew)
	{
		MadmateRole madmate = new();
		this.context.SetOptionSelection(
			madmate.Loader,
			MadmateRole.MadmateOption.IsDontCountAliveCrew,
			isDontCountAliveCrew ? 1 : 0);
		madmate.Initialize();
		return madmate;
	}

	private Assassin createAssassin(bool canKilled, bool canKilledFromNeutral)
	{
		Assassin assassin = (Assassin)ExtremeRoleManager.CombRole[(byte)CombinationRoleType.Avalon].Roles[0].Clone();
		this.context.SetOptionSelection(
			assassin.Loader,
			Assassin.AssassinOption.CanKilled,
			canKilled ? 1 : 0);
		this.context.SetOptionSelection(
			assassin.Loader,
			Assassin.AssassinOption.CanKilledFromNeutral,
			canKilledFromNeutral ? 1 : 0);
		assassin.Initialize();
		return assassin;
	}

	private Leader createLeader(bool canKilledLeader, bool canKillLeader, bool canKilledWhenSolo)
	{
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider
			.GetRequiredService<LiberalDefaultOptionLoader>();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledLeader, canKilledLeader ? 1 : 0);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKillLeader, canKillLeader ? 1 : 0);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.CanKilledWhenLeaderSolo, canKilledWhenSolo ? 1 : 0);
		LiberalMoneyBankSystem bank = ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType,
			() => new LiberalMoneyBankSystem(option));
		LeaderVisual visual = new(bank);
		LeaderCoreOption core = new(option);
		LeaderStatus status = new();
		return new Leader(visual, core, option, status);
	}
}
