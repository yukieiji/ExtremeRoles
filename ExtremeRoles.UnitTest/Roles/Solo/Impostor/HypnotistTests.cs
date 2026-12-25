using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using MonoMod.RuntimeDetour;
using Moq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Compat.Interface;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HypnotistTests : IDisposable
{
	private static readonly FieldInfo dollField = typeof(Hypnotist)
		.GetField("doll", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo timerField = typeof(Hypnotist)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo addedPosField = typeof(Hypnotist)
		.GetField("addedPos", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;
	private readonly MockExtensionsToTextColorHelper? previousTextColorHelper;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;
	private readonly MockMapBehaviourget_InstanceHelper? previousMapHelper;

	public HypnotistTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousTextColorHelper = MockExtensionsToTextColorHelper.Instance;
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.previousMapHelper = MockMapBehaviourget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Hypnotist);
			this.context.SetLobbyMode(false);

			Mock<IGameOptions> opts = new(IntPtr.Zero);
			opts.Setup(o => o.GetInt(Int32OptionNames.NumImpostors)).Returns(2);
			Mock<GameOptionsManager> mgr = new(IntPtr.Zero);
			mgr.SetupGet(m => m.CurrentGameOptions).Returns(opts.Object);
			Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
			optHelper.Setup(h => h.Invoke()).Returns(mgr.Object);
			MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;

			Mock<MockExtensionsToTextColorHelper> textColor = new();
			textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
			MockExtensionsToTextColorHelper.Instance = textColor.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockMapBehaviourget_InstanceHelper.Instance = this.previousMapHelper!;
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		MockExtensionsToTextColorHelper.Instance = this.previousTextColorHelper!;
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Hypnotist);
		Hypnotist role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Hypnotist.HypnotistOption, bool>(Hypnotist.HypnotistOption.IsResetKillCoolWhenDollKill));
		Assert.Equal(0, role.Loader.GetValue<Hypnotist.HypnotistOption, int>(Hypnotist.HypnotistOption.DefaultRedAbilityPart));
	}

	[Fact]
	public void CreateAbility_CreatesButtonAndParsesJson()
	{
		// Arrange
		MethodInfo jsonMethod = typeof(JsonParser).GetMethod(nameof(JsonParser.GetJObjectFromAssembly))!;
		JObject emptyJson = new();
		using Hook jsonHook = new(
			jsonMethod,
			(Func<Func<string, JObject?>, string, JObject?>)((_, _) => emptyJson));
		Hypnotist role = createAwakeHypnotist();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void Doll_FeatMapModuleAccess_EnablesExpectedConsolePermissions()
	{
		// Arrange
		Hypnotist parent = createAsleepHypnotist();
		Doll doll = new(2, 1, parent);

		// Act
		doll.FeatMapModuleAccess(SystemConsoleType.AdminModule);
		doll.FeatMapModuleAccess(SystemConsoleType.SecurityCamera);
		doll.FeatMapModuleAccess(SystemConsoleType.VitalsLabel);

		// Assert
		Assert.True(doll.CanUseAdmin);
		Assert.True(doll.CanUseSecurity);
		Assert.True(doll.CanUseVital);
		Assert.Equal((byte)1, doll.Parent);
		DollStatus status = Assert.IsType<DollStatus>(doll.Status);
		Assert.True(status.IsFakeImpostor);
	}

	[Fact]
	public void AwakeDisplayInfo_ReturnsHypnotistStringsAndColor()
	{
		// Arrange
		Hypnotist role = createAwakeHypnotist();

		// Act
		string awakeName = role.GetColoredRoleName(false);
		string awakeDesc = role.GetFullDescription();
		string awakeImportant = role.GetImportantText();
		string awakeIntro = role.GetIntroDescription();
		Color awakeColor = role.GetNameColor(false);
		Color truthColor = role.GetNameColor(true);
		string fakeOpt = role.GetFakeOptionString();

		// Assert
		Assert.Contains("Hypnotist", awakeName);
		Assert.Contains("Hypnotist", awakeDesc);
		Assert.NotEmpty(awakeImportant);
		Assert.NotEmpty(awakeIntro);
		Assert.Equal(truthColor, awakeColor);
		Assert.Equal(string.Empty, fakeOpt);
	}

	[Fact]
	public void AsleepDisplayInfo_ReturnsImpostorStringsAndRedColor()
	{
		// Arrange
		Hypnotist role = createAsleepHypnotist();

		// Act
		string asleepName = role.GetColoredRoleName(false);
		string asleepDesc = role.GetFullDescription();
		string asleepImportant = role.GetImportantText();
		string asleepIntro = role.GetIntroDescription();
		Color asleepColor = role.GetNameColor(false);

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.NotEmpty(asleepDesc);
		Assert.NotEmpty(asleepImportant);
		Assert.NotEmpty(asleepIntro);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
	}

	[Fact]
	public void AbilityRpc_RedModule_EnablesDollCanKill()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();
		doll.CanKill = false;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Hypnotist.RpcOps.PickUpAbilityModule)
			.Returns((byte)Hypnotist.AbilityModuleType.Red);
		MessageReader reader = readerMock.Object;

		// Act
		Hypnotist.Ability(ref reader);

		// Assert
		Assert.True(doll.CanKill);
	}

	[Fact]
	public void AbilityRpc_BlueModule_EnablesDollAdminAccess()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Hypnotist.RpcOps.PickUpAbilityModule)
			.Returns((byte)Hypnotist.AbilityModuleType.Blue)
			.Returns((byte)SystemConsoleType.AdminModule);
		MessageReader reader = readerMock.Object;

		// Act
		Hypnotist.Ability(ref reader);

		// Assert
		Assert.True(doll.CanUseAdmin);
	}

	[Fact]
	public void AbilityRpc_GrayModule_UnlocksDollCrackingAbility()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();
		Mock<MockMinigameget_InstanceHelper> mgHelper = new();
		mgHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
		MockMinigameget_InstanceHelper.Instance = mgHelper.Object;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Hypnotist.RpcOps.PickUpAbilityModule)
			.Returns((byte)Hypnotist.AbilityModuleType.Gray)
			.Returns((byte)SystemConsoleType.SecurityCamera);
		MessageReader reader = readerMock.Object;

		// Act
		Hypnotist.Ability(ref reader);

		// Assert
		Assert.True(doll.IsAbilityUse());
	}

	[Fact]
	public void AbilityRpc_ResetDollKillButton_DisablesDollCanKill()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();
		doll.CanKill = true;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Hypnotist.RpcOps.ResetDollKillButton);
		MessageReader reader = readerMock.Object;

		// Act
		Hypnotist.Ability(ref reader);

		// Assert
		Assert.False(doll.CanKill);
	}

	[Fact]
	public void AbilityRpc_WhenRoleMissing_LeavesDollCanKillUnchanged()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();
		doll.CanKill = true;
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)Hypnotist.RpcOps.ResetDollKillButton);
		MessageReader reader = readerMock.Object;

		// Act
		Hypnotist.Ability(ref reader);

		// Assert
		Assert.True(doll.CanKill);
	}

	[Fact]
	public void Update_WhenTimerExpires_SendsResetRpcAndDisablesDollCanKill()
	{
		// Arrange
		var (role, doll) = setupHypnotistWithDoll();
		doll.CanKill = true;
		role.EnableKillTimer();
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		byte[] expectedBytes = [(byte)1, (byte)Hypnotist.RpcOps.ResetDollKillButton];
		Assert.False(doll.CanKill);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenAwakeWithDolls_SendsResetRpcAndDisablesDollCanKill()
	{
		// Arrange
		var (role, doll) = setupHypnotistWithDoll();
		doll.CanKill = true;
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		byte[] expectedBytes = [(byte)1, (byte)Hypnotist.RpcOps.ResetDollKillButton];
		Assert.False(doll.CanKill);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
	}

	[Fact]
	public void HookMurderPlayer_WhenSourceIsDoll_ResetsLocalKillTimer()
	{
		// Arrange
		var (role, _) = setupHypnotistWithDoll();
		var (dollPlayer, _) = RoleTestContext.CreatePlayerMock(2, "DollPlayer", Vector3.zero, false, false);
		this.context.LocalPlayerMock.Object.killTimer = 1.0f;
		FieldInfo defaultCoolField = typeof(Hypnotist).GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		defaultCoolField.SetValue(role, 25.0f);

		// Act
		role.HookMurderPlayer(dollPlayer.Object, this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(25.0f, this.context.LocalPlayerMock.Object.killTimer, 2);
	}

	[Fact]
	public void RemoveDoll_RemovesPlayerFromDollSet()
	{
		// Arrange
		var (role, _) = setupHypnotistWithDoll();

		// Act
		role.RemoveDoll(2);

		// Assert
		HashSet<byte> dolls = (HashSet<byte>)dollField.GetValue(role)!;
		Assert.DoesNotContain((byte)2, dolls);
	}

	[Fact]
	public void RemoveAbilityPartPos_RemovesPositionFromAddedList()
	{
		// Arrange
		Hypnotist role = createAwakeHypnotist();
		List<Vector3> addedPos = (List<Vector3>)addedPosField.GetValue(role)!;
		Vector3 pos = new(1.0f, 2.0f, 0.0f);
		addedPos.Add(pos);

		// Act
		role.RemoveAbilityPartPos(pos);

		// Assert
		Assert.Empty(addedPos);
	}

	[Fact]
	public void Doll_GetTargetRoleSeeColor_WhenParent_ReturnsImpostorRed()
	{
		// Arrange
		var (role, doll) = setupHypnotistWithDoll();

		// Act
		Color color = doll.GetTargetRoleSeeColor(role, 1);

		// Assert
		Assert.Equal(Palette.ImpostorRed, color);
	}

	[Fact]
	public void Doll_GetTargetRoleSeeColor_WhenOtherRole_ReturnsWhite()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();

		// Act
		Color color = doll.GetTargetRoleSeeColor(new SpecialCrew(), 3);

		// Assert
		Assert.Equal(Palette.White, color);
	}

	[Fact]
	public void Doll_IsSameTeam_WithParentImpostor_ReturnsTrue()
	{
		// Arrange
		var (role, doll) = setupHypnotistWithDoll();

		// Act
		bool sameAsImp = doll.IsSameTeam(role);

		// Assert
		Assert.True(sameAsImp);
	}

	[Fact]
	public void Doll_IsSameTeam_WithCrew_ReturnsFalse()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();

		// Act
		bool sameAsCrew = doll.IsSameTeam(new SpecialCrew());

		// Assert
		Assert.False(sameAsCrew);
	}

	[Fact]
	public void Doll_ModifiedWinPlayer_WhenImpostorsWin_AddsDollToWinners()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "DollPlayer", Vector3.zero, false, false);
		WinnerContainer winners = new();
		winners.AddPool(p2Info.Object);

		// Act
		doll.ModifiedWinPlayer(p2Info.Object, GameOverReason.ImpostorsByKill, winners);

		// Assert
		Assert.Single(winners.PlusedWinner);
	}

	[Fact]
	public void Doll_ModifiedWinPlayer_WhenCrewmatesWin_DoesNotAddDollToWinners()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "DollPlayer", Vector3.zero, false, false);
		WinnerContainer winners = new();
		winners.AddPool(p2Info.Object);

		// Act
		doll.ModifiedWinPlayer(p2Info.Object, GameOverReason.CrewmatesByTask, winners);

		// Assert
		Assert.Empty(winners.PlusedWinner);
	}

	[Fact]
	public void Doll_IsAbilityUse_WhenCommonUseAvailable_ReturnsTrue()
	{
		// Arrange
		var (_, doll) = setupHypnotistWithDoll();
		doll.UnlockCrakingAbility(SystemConsoleType.SecurityCamera);
		Mock<MockMinigameget_InstanceHelper> mgHelper = new();
		mgHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
		MockMinigameget_InstanceHelper.Instance = mgHelper.Object;
		Mock<MockMapBehaviourget_InstanceHelper> mapHelper = new();
		mapHelper.Setup(h => h.Invoke()).Returns((MapBehaviour)null!);
		MockMapBehaviourget_InstanceHelper.Instance = mapHelper.Object;

		// Act
		bool canUse = doll.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenAsleep_ReturnsFalse()
	{
		// Arrange
		Hypnotist role = createAsleepHypnotist();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenAsleep_IncrementsKillCount()
	{
		// Arrange
		Hypnotist role = createAsleepHypnotist();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		FieldInfo killCountField = typeof(Hypnotist).GetField("killCount", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		bool killOk = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Assert
		Assert.True(killOk);
		Assert.Equal(1, (int)killCountField.GetValue(role)!);
	}

	private (Hypnotist role, Doll doll) setupHypnotistWithDoll()
	{
		Hypnotist role = createAwakeHypnotist();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "DollPlayer", Vector3.zero, false, false);
		Doll doll = new(2, 1, role);
		ExtremeRoleManager.GameRole[2] = doll;
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		HashSet<byte> dolls = (HashSet<byte>)dollField.GetValue(role)!;
		dolls.Add(2);
		return (role, doll);
	}

	private Hypnotist createAwakeHypnotist()
	{
		Hypnotist role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Hypnotist.HypnotistOption.AwakeCheckImpostorNum, 1);
		this.context.SetOptionSelection(role.Loader, Hypnotist.HypnotistOption.AwakeCheckTaskGage, 0);
		this.context.SetOptionSelection(role.Loader, Hypnotist.HypnotistOption.AwakeKillCount, 0);
		this.context.SetOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, 1);
		role.HasOtherKillCool = true;
		role.HasOtherKillRange = true;
		role.Initialize();
		return role;
	}

	private static Hypnotist createAsleepHypnotist()
	{
		Hypnotist role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
