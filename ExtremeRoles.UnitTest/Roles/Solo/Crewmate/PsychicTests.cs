using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class PsychicTests : IDisposable
{
	private static readonly FieldInfo chatReportField = typeof(MeetingReporter)
		.GetField("chatReport", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;

	public PsychicTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.PsychicPsychic);
			MeetingReporter.Reset();
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MeetingReporter.Reset();
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Psychic);
		Psychic role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(30, role.Loader.GetValue<Psychic.PsychicOption, int>(Psychic.PsychicOption.AwakeTaskGage));
		Assert.Equal(2, role.Loader.GetValue<Psychic.PsychicOption, int>(Psychic.PsychicOption.AwakeDeadPlayerNum));
		Assert.False(role.Loader.GetValue<Psychic.PsychicOption, bool>(Psychic.PsychicOption.IsUpgradeAbility));
		Assert.Equal(70, role.Loader.GetValue<Psychic.PsychicOption, int>(Psychic.PsychicOption.UpgradeTaskGage));
		Assert.Equal(5, role.Loader.GetValue<Psychic.PsychicOption, int>(Psychic.PsychicOption.UpgradeDeadPlayerNum));
		Assert.Equal(1, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeThresholdsAreZero_AwakesAndKeepsOtherVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic role = createInitializedPsychic(0, 0, false, 7, 5, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.True(isAwake);
		Assert.True(role.HasOtherVision);
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeThresholdsArePositive_StaysAsleepAndDisablesOtherVision()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, true);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.False(isAwake);
		Assert.False(role.HasOtherVision);
	}

	[Theory]
	[InlineData(true, true)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	public void GetColoredRoleName_WhenAwakeOrTruthColor_ReturnsPsychicName(bool isTruthColor, bool isLobby)
	{
		// Arrange
		this.context.SetLobbyMode(isLobby);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		string roleName = role.GetColoredRoleName(isTruthColor);

		// Assert
		Assert.Contains("Psychic", roleName);
		Assert.DoesNotContain("Crewmate", roleName);
	}

	[Fact]
	public void GetColoredRoleName_WhenNotAwakeAndNotTruthColor_ReturnsCrewmateName()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		string roleName = role.GetColoredRoleName(false);

		// Assert
		Assert.Contains("Crewmate", roleName);
		Assert.DoesNotContain("Psychic", roleName);
	}

	[Fact]
	public void GetFullDescription_WhenNotAwake_ReturnsCrewmateFullDescription()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		string desc = role.GetFullDescription();

		// Assert
		Assert.Equal("CrewmateFullDescription", desc);
	}

	[Fact]
	public void GetFullDescription_WhenAwake_ReturnsPsychicFullDescription()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		string desc = role.GetFullDescription();

		// Assert
		Assert.Equal("PsychicFullDescription", desc);
	}

	[Fact]
	public void GetImportantText_WhenNotAwake_ReturnsCrewmateImportantText()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("Crewmate", text);
		Assert.Contains("crewImportantText", text);
	}

	[Fact]
	public void GetImportantText_WhenAwake_ReturnsPsychicImportantText()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("Psychic", text);
		Assert.DoesNotContain("crewImportantText", text);
	}

	[Fact]
	public void GetIntroDescription_WhenNotAwake_ReturnsCrewBlurb()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		string desc = role.GetIntroDescription();

		// Assert
		Assert.Contains("CrewBlurb", desc);
	}

	[Fact]
	public void GetIntroDescription_WhenAwake_ReturnsPsychicIntroDescription()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		string desc = role.GetIntroDescription();

		// Assert
		Assert.Contains("PsychicIntroDescription", desc);
	}

	[Fact]
	public void GetNameColor_WhenNotAwakeAndNotTruthColor_ReturnsWhite()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		Color asleepColor = role.GetNameColor(false);

		// Assert
		Assert.Equal(Palette.White, asleepColor);
	}

	[Fact]
	public void GetNameColor_WhenTruthColor_ReturnsPsychicSyentyietu()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, false);

		// Act
		Color truthColor = role.GetNameColor(true);

		// Assert
		Assert.Equal(ColorPalette.PsychicSyentyietu, truthColor);
	}

	[Fact]
	public void CreateAbility_CreatesActivatingCountButtonWithCrewmateLabel()
	{
		// Arrange
		Psychic role = createInitializedPsychic(0, 0, false, 7, 5, false);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.IsType<ActivatingCountBehavior>(role.Button!.Behavior);
		Assert.Same(this.context.CrewmateLabelMaterialMock.Object, this.context.ButtonLabelTextMock.Object.fontMaterial);
	}

	[Fact]
	public void Update_WhenTaskOrDeadCountInsufficient_StaysAsleepAndHidesButton()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var (p2, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var (p3, aliveInfo) = RoleTestContext.CreatePlayerMock(3, "Alive", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p3.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object, aliveInfo.Object);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, false, false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, true);
		role.CreateAbility();
		this.context.ClearButtonSetActiveCalls();

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
		Assert.Equal([false], this.context.ButtonSetActiveCalls);
	}

	[Fact]
	public void Update_WhenTaskAndDeadCountMeetThreshold_AwakesRestoresVisionAndShowsButton()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var (p2, dead1) = RoleTestContext.CreatePlayerMock(2, "Dead1", Vector3.zero, true, false);
		var (p3, dead2) = RoleTestContext.CreatePlayerMock(3, "Dead2", Vector3.zero, true, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p3.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, dead1.Object, dead2.Object);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, false, false);
		Psychic role = createInitializedPsychic(3, 2, false, 7, 5, true);
		role.CreateAbility();
		this.context.ClearButtonSetActiveCalls();

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.Equal([true], this.context.ButtonSetActiveCalls);
	}

	[Fact]
	public void CheckAbility_WhenStandingStillAfterUseAbility_ReturnsTrue()
	{
		// Arrange
		Psychic role = createInitializedPsychic(0, 0, false, 7, 5, false);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 2.0f));
		role.UseAbility();

		// Act
		bool stillCanCheck = role.CheckAbility();

		// Assert
		Assert.True(stillCanCheck);
	}

	[Fact]
	public void CheckAbility_WhenPlayerMovedAfterUseAbility_ReturnsFalse()
	{
		// Arrange
		Psychic role = createInitializedPsychic(0, 0, false, 7, 5, false);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 2.0f));
		role.UseAbility();
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(5.0f, 2.0f));

		// Act
		bool movedCanCheck = role.CheckAbility();

		// Assert
		Assert.False(movedCanCheck);
	}

	[Fact]
	public void CheckAbility_AfterForceAbilityOff_ReturnsFalse()
	{
		// Arrange
		Psychic role = createInitializedPsychic(0, 0, false, 7, 5, false);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(1.0f, 2.0f));
		role.UseAbility();
		role.ForceAbilityOff();

		// Act
		bool offCanCheck = role.CheckAbility();

		// Assert
		Assert.False(offCanCheck);
	}

	[Fact]
	public void IsAbilityUse_WhenAsleep_ReturnsFalse()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic asleepRole = createInitializedPsychic(3, 0, false, 7, 5, false);

		// Act
		bool canUse = asleepRole.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenAwake_ReturnsTrue()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Psychic awakeRole = createInitializedPsychic(0, 0, false, 7, 5, false);

		// Act
		bool canUse = awakeRole.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void HookReportButton_AfterCleanUp_RecordsAliveCountsAndReportsInMeeting()
	{
		// Arrange
		var (p2, impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (p3, neuInfo) = RoleTestContext.CreatePlayerMock(3, "Neu", Vector3.zero, false, false);
		var (p4, deadImpInfo) = RoleTestContext.CreatePlayerMock(4, "DeadImp", Vector3.zero, true, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p3.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p4.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, impInfo.Object, neuInfo.Object, deadImpInfo.Object);

		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new Jester();
		ExtremeRoleManager.GameRole[4] = new SpecialImpostor();

		Psychic role = createInitializedPsychic(0, 0, false, 7, 5, false);
		role.CreateAbility();
		role.UseAbility();
		role.CleanUp();

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Queue<IStringSerializer> reports = getChatReports();
		Assert.Single(reports);
		string text = reports.Peek().ToString()!;
		Assert.Contains("PsychicPsychicResult", text);
		Assert.Contains("Impostor", text);
		Assert.Contains("Neutral", text);
		Assert.Contains("Liberal", text);
	}

	[Fact]
	public void HookBodyReport_WhenUpgraded_IncludesRoleIdsInReport()
	{
		// Arrange
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(GameModes.Normal);
		var (p2, impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, impInfo.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();

		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 2, 2, false, false);
		Psychic role = createInitializedPsychic(0, 0, true, 0, 0, false);
		role.CreateAbility();
		role.Update(rolePlayer);
		role.UseAbility();
		role.CleanUp();

		// Act
		role.HookBodyReport(rolePlayer, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Queue<IStringSerializer> reports = getChatReports();
		Assert.Single(reports);
		string text = reports.Peek().ToString()!;
		Assert.Contains("PsychicPsychicStrAliveRole", text);
		Assert.Contains("SpecialImpostor", text);
	}

	[Fact]
	public void ResetOnMeetingEnd_ClearsRecordedCounters()
	{
		// Arrange
		Psychic role = createInitializedPsychic(0, 0, false, 7, 5, false);
		role.CreateAbility();
		role.UseAbility();
		role.CleanUp();
		FieldInfo countersField = typeof(Psychic).GetField("counters", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		var counters = (List<Psychic.AlivePlayerCounter>)countersField.GetValue(role)!;
		Assert.Empty(counters);
	}

	[Fact]
	public void TeamCounter_AddToStringBuilder_WithoutRoleIds_OmitsAliveRoleHeader()
	{
		// Arrange
		Psychic.TeamCounter counter = new();
		counter.Add(ExtremeRoleId.Jester);
		counter.Add((ExtremeRoleId)RoleTypes.Impostor);
		StringBuilder builder = new();

		// Act
		counter.AddToStringBuilder(builder, false);

		// Assert
		string result = builder.ToString();
		Assert.DoesNotContain("PsychicPsychicStrAliveRole", result);
		Assert.DoesNotContain("Jester", result);
	}

	[Fact]
	public void TeamCounter_AddToStringBuilder_WithRoleIds_IncludesAllRoles()
	{
		// Arrange
		Psychic.TeamCounter counter = new();
		counter.Add(ExtremeRoleId.Jester);
		counter.Add((ExtremeRoleId)RoleTypes.Impostor);
		StringBuilder builder = new();

		// Act
		counter.AddToStringBuilder(builder, true);

		// Assert
		string result = builder.ToString();
		Assert.Contains("PsychicPsychicStrAliveRole", result);
		Assert.Contains("Jester", result);
		Assert.Contains("Impostor", result);
	}

	[Fact]
	public void TeamCounter_Serialize_WithRoleIds_WritesCountLengthAndAllRoleIds()
	{
		// Arrange
		Psychic.TeamCounter counter = new();
		counter.Add(ExtremeRoleId.Jester);
		counter.Add((ExtremeRoleId)RoleTypes.Impostor);
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();

		// Act
		counter.Serialize(caller, true);

		// Assert
		Assert.Equal([2, 2, (int)ExtremeRoleId.Jester, (int)RoleTypes.Impostor], this.context.WrittenPackedInts);
	}

	[Fact]
	public void TeamCounter_SerializeAndDeserialize_RoundTripsMultipleRoleIds()
	{
		// Arrange
		Psychic.TeamCounter counter = new();
		counter.Add(ExtremeRoleId.Jester);
		counter.Add((ExtremeRoleId)RoleTypes.Impostor);
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();
		counter.Serialize(caller, true);

		StringBuilder expectedBuilder = new();
		counter.AddToStringBuilder(expectedBuilder, true);

		Mock<MessageReader> readerMock = new();
		var seq = readerMock.SetupSequence(r => r.ReadPackedInt32());
		foreach (int v in this.context.WrittenPackedInts)
		{
			seq.Returns(v);
		}

		// Act
		Psychic.TeamCounter restored = Psychic.TeamCounter.Deserialize(readerMock.Object, true);
		StringBuilder actualBuilder = new();
		restored.AddToStringBuilder(actualBuilder, true);

		// Assert
		Assert.Equal(expectedBuilder.ToString(), actualBuilder.ToString());
		readerMock.Verify(r => r.ReadPackedInt32(), Times.Exactly(this.context.WrittenPackedInts.Count));
	}

	[Fact]
	public void TeamCounter_SerializeAndDeserialize_WithZeroRoleIds_DoesNotReadExtraValues()
	{
		// Arrange
		Psychic.TeamCounter counter = new();
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();
		counter.Serialize(caller, true);

		StringBuilder expectedBuilder = new();
		counter.AddToStringBuilder(expectedBuilder, true);

		Mock<MessageReader> readerMock = new();
		var seq = readerMock.SetupSequence(r => r.ReadPackedInt32());
		foreach (int v in this.context.WrittenPackedInts)
		{
			seq.Returns(v);
		}

		// Act
		Psychic.TeamCounter restored = Psychic.TeamCounter.Deserialize(readerMock.Object, true);
		StringBuilder actualBuilder = new();
		restored.AddToStringBuilder(actualBuilder, true);

		// Assert
		Assert.Equal([0, 0], this.context.WrittenPackedInts);
		Assert.Equal(expectedBuilder.ToString(), actualBuilder.ToString());
		readerMock.Verify(r => r.ReadPackedInt32(), Times.Exactly(2));
	}

	[Fact]
	public void AlivePlayerCounter_Serialize_WithoutRoleIds_WritesImpostorNeutralLiberalOrder()
	{
		// Arrange
		var (_, impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (_, neu1Info) = RoleTestContext.CreatePlayerMock(3, "Neu1", Vector3.zero, false, false);
		var (_, neu2Info) = RoleTestContext.CreatePlayerMock(4, "Neu2", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, impInfo.Object, neu1Info.Object, neu2Info.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new Jester();
		ExtremeRoleManager.GameRole[4] = new Jester();

		Psychic.AlivePlayerCounter counter = new();
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();

		// Act
		counter.Serialize(caller, false);

		// Assert (dictionary order: Impostor=1, Neutral=2, Liberal=0)
		Assert.Equal([1, 2, 0], this.context.WrittenPackedInts);
	}

	[Fact]
	public void AlivePlayerCounter_ToString_IncludesAllThreeTeams()
	{
		// Arrange
		var (_, impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (_, neuInfo) = RoleTestContext.CreatePlayerMock(3, "Neu", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, impInfo.Object, neuInfo.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new Jester();
		Psychic.AlivePlayerCounter counter = new();

		// Act
		string text = counter.ToString(false);

		// Assert
		Assert.Contains("Neutral", text);
		Assert.Contains("Impostor", text);
		Assert.Contains("Liberal", text);
	}

	[Fact]
	public void AlivePlayerCounter_SerializeAndDeserialize_RoundTripsAllTeamsInMatchingOrder()
	{
		// Arrange
		var (_, impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (_, neu1Info) = RoleTestContext.CreatePlayerMock(3, "Neu1", Vector3.zero, false, false);
		var (_, neu2Info) = RoleTestContext.CreatePlayerMock(4, "Neu2", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, impInfo.Object, neu1Info.Object, neu2Info.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new Jester();
		ExtremeRoleManager.GameRole[4] = new Jester();

		Psychic.AlivePlayerCounter counter = new();
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();
		counter.Serialize(caller, false);

		Mock<MessageReader> readerMock = new();
		var seq = readerMock.SetupSequence(r => r.ReadPackedInt32());
		foreach (int v in this.context.WrittenPackedInts)
		{
			seq.Returns(v);
		}

		// Act
		Psychic.AlivePlayerCounter restored = Psychic.AlivePlayerCounter.Deserialize(readerMock.Object, false);

		// Assert
		Assert.Equal(counter.ToString(false), restored.ToString(false));
		readerMock.Verify(r => r.ReadPackedInt32(), Times.Exactly(this.context.WrittenPackedInts.Count));
	}

	[Fact]
	public void AlivePlayerCounter_SerializeAndDeserialize_WithRoleIds_RoundTripsCountsAndRoleIds()
	{
		// Arrange
		var (_, impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (_, neu1Info) = RoleTestContext.CreatePlayerMock(3, "Neu1", Vector3.zero, false, false);
		var (_, neu2Info) = RoleTestContext.CreatePlayerMock(4, "Neu2", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, impInfo.Object, neu1Info.Object, neu2Info.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new Jester();
		ExtremeRoleManager.GameRole[4] = new Jester();

		Psychic.AlivePlayerCounter counter = new();
		using RPCOperator.RpcCaller caller = RPCOperator.CreateCaller(RPCOperator.Command.MeetingReporterRpc);
		this.context.ResetRpcBuffers();
		counter.Serialize(caller, true);

		Mock<MessageReader> readerMock = new();
		var seq = readerMock.SetupSequence(r => r.ReadPackedInt32());
		foreach (int v in this.context.WrittenPackedInts)
		{
			seq.Returns(v);
		}

		// Act
		Psychic.AlivePlayerCounter restored = Psychic.AlivePlayerCounter.Deserialize(readerMock.Object, true);

		// Assert
		Assert.Equal(counter.ToString(true), restored.ToString(true));
		readerMock.Verify(r => r.ReadPackedInt32(), Times.Exactly(this.context.WrittenPackedInts.Count));
	}

	private Psychic createInitializedPsychic(
		int awakeTaskGageSelection,
		int awakeDeadPlayerNumSelection,
		bool isUpgradeAbility,
		int upgradeTaskGageSelection,
		int upgradeDeadPlayerNumSelection,
		bool hasOtherVision)
	{
		Psychic role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Psychic.PsychicOption.AwakeTaskGage, awakeTaskGageSelection);
		this.context.SetOptionSelection(role.Loader, Psychic.PsychicOption.AwakeDeadPlayerNum, awakeDeadPlayerNumSelection);
		this.context.SetOptionSelection(role.Loader, Psychic.PsychicOption.IsUpgradeAbility, isUpgradeAbility ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Psychic.PsychicOption.UpgradeTaskGage, upgradeTaskGageSelection);
		this.context.SetOptionSelection(role.Loader, Psychic.PsychicOption.UpgradeDeadPlayerNum, upgradeDeadPlayerNumSelection);
		this.context.SetOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, hasOtherVision ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static Queue<IStringSerializer> getChatReports()
	{
		return (Queue<IStringSerializer>)chatReportField.GetValue(MeetingReporter.Instance)!;
	}
}
