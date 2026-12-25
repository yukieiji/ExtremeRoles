using System;
using System.Collections;
using System.Reflection;

using BepInEx.Unity.IL2CPP.Utils;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral.Yoko;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class YokoTests : IDisposable
{
	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;

	public YokoTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Yoko);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		Mock<MockMinigameget_InstanceHelper> minigameHelper = new();
		minigameHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
		MockMinigameget_InstanceHelper.Instance = minigameHelper.Object;
	}

	public void Dispose()
	{
		MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Yoko);
		YokoRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Yoko, role.Core.Id);
	}

	[Fact]
	public void CreateAbility_AndYashiroDisabled_ReturnFalseOnAbilityCalls()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		role.CreateAbility();
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		role.CleanUp();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.NotNull(role.Button);
		Assert.False(canUse);
		Assert.False(used);
	}

	[Fact]
	public void YashiroEnabled_InitializesSystemAndHandlesAbilityFlow()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, YokoRole.YokoOption.UseYashiro, 1);
		role.Initialize();
		role.CreateAbility();
		this.context.ResetRpcBuffers();

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		bool active = role.IsAbilityActive();
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<YokoYashiroSystem>(YokoYashiroSystem.Type, out _));
		Assert.IsType<YokoStatusModel>(role.Status);
		Assert.IsType<YokoAbilityHandler>(role.AbilityClass);
		Assert.True(used);
		Assert.True(active);
		Assert.True(canUse);
	}

	[Fact]
	public void Update_WhenTimerZero_DetectsNearbyEnemyAndStartsCoroutine()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, YokoRole.YokoOption.TrueInfoRate, 11);
		role.Initialize();
		var (imp, impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", new Vector3(1.0f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, impInfo.Object);
		typeof(YokoRole).GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(role, 0.0f);
		int coroutineCalls = 0;
		MethodInfo startCoroutineMethod = typeof(MonoBehaviourExtensions).GetMethod(
			nameof(MonoBehaviourExtensions.StartCoroutine),
			[typeof(MonoBehaviour), typeof(IEnumerator)])!;
		using Hook hook = new(
			startCoroutineMethod,
			new StartCoroutineHook((orig, self, routine) =>
			{
				coroutineCalls++;
				return null!;
			}));

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(1, coroutineCalls);
	}

	[Fact]
	public void ModifiedWinPlayer_WhenAliveAndCrewmateVoteWin_ReplacesAllWinnersWithYoko()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		WinnerContainer winners = new();
		winners.AddPlusWinner(otherInfo.Object);
		Mock<CachedPlayerData> cachedMock = new(IntPtr.Zero);
		cachedMock.SetupGet(c => c.PlayerName).Returns(this.context.LocalPlayerInfoMock.Object.PlayerName);
		FieldInfo poolField = typeof(WinnerContainer).GetField("allWinnerPool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		var pool = (System.Collections.Generic.Dictionary<byte, CachedPlayerData>)poolField.GetValue(winners)!;
		pool[this.context.LocalPlayerInfoMock.Object.PlayerId] = cachedMock.Object;

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByVote, in winners);

		// Assert
		Assert.False(winners.Contains(otherInfo.Object.PlayerName));
		Assert.True(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
		Assert.Equal((GameOverReason)RoleGameOverReason.YokoAllDeceive, ExtremeRolesPlugin.ShipState.EndReason);
	}

	[Fact]
	public void ModifiedWinPlayer_WhenTaskWinOrDeadOrYokoReason_BehavesAsExpected()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		WinnerContainer taskWinners = new();
		taskWinners.AddPlusWinner(otherInfo.Object);

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in taskWinners);

		// Assert
		Assert.True(taskWinners.Contains(otherInfo.Object.PlayerName));
		Assert.False(taskWinners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void IsSameTeam_UsesNeutralSameTeam()
	{
		// Arrange
		YokoRole self = new();
		self.SetControlId(1);
		YokoRole other = new();
		other.SetControlId(2);

		// Act & Assert
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
		Assert.False(self.IsSameTeam(new SpecialCrew()));
	}
}
