using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Compat.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HypnotistTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;
	private readonly MockExtensionsToTextColorHelper? previousTextColorHelper;

	public HypnotistTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousTextColorHelper = MockExtensionsToTextColorHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Hypnotist);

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

	public void Dispose()
	{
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
	public void Doll_FeatMapModuleAccess_EnablesExpectedConsolePermissions()
	{
		// Arrange
		Hypnotist parent = new();
		parent.CreateRoleAllOption();
		parent.Initialize();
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
	public void AbilityRpc_DisplayInfo_Awake_Timer_AndDollLifecycle_CoverBranches()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(GameModes.Normal);
		var jsonMethod = typeof(ExtremeRoles.Helper.JsonParser).GetMethod(nameof(ExtremeRoles.Helper.JsonParser.GetJObjectFromAssembly))!;
		var emptyJson = (Newtonsoft.Json.Linq.JObject)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Newtonsoft.Json.Linq.JObject));
		using var jsonHook = new MonoMod.RuntimeDetour.Hook(
			jsonMethod,
			(Func<Func<string, Newtonsoft.Json.Linq.JObject?>, string, Newtonsoft.Json.Linq.JObject?>)((_, _) => emptyJson));
		var startCoMethod = typeof(BepInEx.Unity.IL2CPP.Utils.MonoBehaviourExtensions)
			.GetMethod("StartCoroutine", [typeof(MonoBehaviour), typeof(System.Collections.IEnumerator)])!;
		using var coHook = new MonoMod.RuntimeDetour.Hook(
			startCoMethod,
			(Func<Func<MonoBehaviour, System.Collections.IEnumerator, Coroutine?>, MonoBehaviour, System.Collections.IEnumerator, Coroutine?>)((_, _, _) => null));

		Hypnotist role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Hypnotist.HypnotistOption.AwakeCheckImpostorNum, 1);
		this.context.SetOptionSelection(role.Loader, Hypnotist.HypnotistOption.AwakeCheckTaskGage, 0);
		this.context.SetOptionSelection(role.Loader, Hypnotist.HypnotistOption.AwakeKillCount, 0);
		this.context.SetOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, 1);
		role.HasOtherKillCool = true;
		role.HasOtherKillRange = true;
		role.Initialize();
		role.CreateAbility();

		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "DollPlayer", Vector3.zero, false, false);
		var doll = new Doll(2, 1, role);
		ExtremeRoleManager.GameRole[2] = doll;
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		var dollField = typeof(Hypnotist).GetField("doll", BindingFlags.NonPublic | BindingFlags.Instance)!;
		var dolls = (HashSet<byte>)dollField.GetValue(role)!;
		dolls.Add(2);

		// Act - awake display info
		string awakeName = role.GetColoredRoleName(false);
		string awakeDesc = role.GetFullDescription();
		string awakeImportant = role.GetImportantText();
		string awakeIntro = role.GetIntroDescription();
		Color awakeColor = role.GetNameColor(false);
		Color truthColor = role.GetNameColor(true);
		string fakeOpt = role.GetFakeOptionString();

		// Act - RPC PickUpAbilityModule Red / Blue / Gray / Reset / Unknown / MissingRole
		Mock<MessageReader> redMock = new();
		redMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Hypnotist.RpcOps.PickUpAbilityModule)
			.Returns((byte)Hypnotist.AbilityModuleType.Red);
		MessageReader redReader = redMock.Object;
		Hypnotist.Ability(ref redReader);

		Mock<MessageReader> blueMock = new();
		blueMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Hypnotist.RpcOps.PickUpAbilityModule)
			.Returns((byte)Hypnotist.AbilityModuleType.Blue)
			.Returns((byte)SystemConsoleType.AdminModule);
		MessageReader blueReader = blueMock.Object;
		Hypnotist.Ability(ref blueReader);

		Mock<MessageReader> grayMock = new();
		grayMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Hypnotist.RpcOps.PickUpAbilityModule)
			.Returns((byte)Hypnotist.AbilityModuleType.Gray)
			.Returns((byte)SystemConsoleType.SecurityCamera);
		MessageReader grayReader = grayMock.Object;
		Hypnotist.Ability(ref grayReader);

		Mock<MessageReader> resetMock = new();
		resetMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)1)
			.Returns((byte)Hypnotist.RpcOps.ResetDollKillButton);
		MessageReader resetReader = resetMock.Object;
		Hypnotist.Ability(ref resetReader);

		Mock<MessageReader> nullRoleMock = new();
		nullRoleMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)Hypnotist.RpcOps.ResetDollKillButton);
		MessageReader nullRoleReader = nullRoleMock.Object;
		Hypnotist.Ability(ref nullRoleReader);

		// Act - timer, hook, meeting resets, remove, Doll helpers
		role.EnableKillTimer();
		FieldInfo timerField = typeof(Hypnotist).GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();
		role.Update(this.context.LocalPlayerMock.Object);
		role.HookMurderPlayer(p2.Object, this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);
		role.RemoveAbilityPartPos(Vector3.zero);
		Color seeParent = doll.GetTargetRoleSeeColor(role, 1);
		Color seeOther = doll.GetTargetRoleSeeColor(new SpecialCrew(), 3);
		string dollDesc = doll.GetFullDescription();
		bool sameAsImp = doll.IsSameTeam(role);
		bool sameAsCrew = doll.IsSameTeam(new SpecialCrew());
		var winners = new ExtremeRoles.Module.GameResult.WinnerContainer();
		winners.AddPool(p2Info.Object);
		doll.ModifiedWinPlayer(p2Info.Object, GameOverReason.ImpostorsByKill, winners);
		doll.ModifiedWinPlayer(p2Info.Object, GameOverReason.CrewmatesByTask, winners);
		bool dollCanUse;
		var prevMinigame = MockMinigameget_InstanceHelper.Instance;
		Mock<MockMinigameget_InstanceHelper> mgHelper = new();
		mgHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
		MockMinigameget_InstanceHelper.Instance = mgHelper.Object;
		var prevMap = MockMapBehaviourget_InstanceHelper.Instance;
		Mock<MockMapBehaviourget_InstanceHelper> mapHelper = new();
		mapHelper.Setup(h => h.Invoke()).Returns((MapBehaviour)null!);
		MockMapBehaviourget_InstanceHelper.Instance = mapHelper.Object;
		try
		{
			doll.UnlockCrakingAbility(SystemConsoleType.AdminModule);
			doll.UnlockCrakingAbility(SystemConsoleType.VitalsLabel);
			dollCanUse = doll.IsAbilityUse();
			doll.ResetOnMeetingStart();
			doll.ResetOnMeetingEnd(null);
		}
		finally
		{
			MockMapBehaviourget_InstanceHelper.Instance = prevMap!;
			MockMinigameget_InstanceHelper.Instance = prevMinigame!;
		}
		role.AllReset(this.context.LocalPlayerMock.Object);
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, p2.Object);
		role.ExiledAction(this.context.LocalPlayerMock.Object);
		doll.RemoveParent(2);
		role.RemoveDoll(2);

		// Assert
		Assert.NotNull(role.Button);
		Assert.Contains("Hypnotist", awakeName);
		Assert.Contains("Hypnotist", awakeDesc);
		Assert.NotEmpty(awakeImportant);
		Assert.NotEmpty(awakeIntro);
		Assert.Equal(truthColor, awakeColor);
		Assert.Equal(string.Empty, fakeOpt);
		Assert.True(doll.CanUseAdmin);
		Assert.Equal(Palette.ImpostorRed, seeParent);
		Assert.Equal(Palette.White, seeOther);
		Assert.NotEmpty(dollDesc);
		Assert.True(sameAsImp);
		Assert.False(sameAsCrew);
		Assert.Single(winners.PlusedWinner);
		Assert.True(dollCanUse);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void AsleepDisplayInfo_AndTryRolePlayerKillTo_CoverAsleepBranches()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		Hypnotist role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		string asleepName = role.GetColoredRoleName(false);
		string asleepDesc = role.GetFullDescription();
		string asleepImportant = role.GetImportantText();
		string asleepIntro = role.GetIntroDescription();
		Color asleepColor = role.GetNameColor(false);
		bool canUseAsleep = role.IsAbilityUse();
		bool killOk = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.NotEmpty(asleepDesc);
		Assert.NotEmpty(asleepImportant);
		Assert.NotEmpty(asleepIntro);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
		Assert.False(canUseAsleep);
		Assert.True(killOk);
	}
}
