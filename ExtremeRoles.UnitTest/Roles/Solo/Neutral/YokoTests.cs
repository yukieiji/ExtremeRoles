using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using BepInEx.Unity.IL2CPP.Utils;
using Hazel;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination.HeroAcademia;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Crewmate.Fencer;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral.Missionary;
using ExtremeRoles.Roles.Solo.Neutral.Yoko;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class YokoTests : IDisposable
{
	private static readonly FieldInfo timerField = typeof(YokoRole)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo isEnemyMethod = typeof(YokoRole)
		.GetMethod("isEnemy", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;
	private readonly MockMinigameget_InstanceHelper? previousMinigameHelper;

	public YokoTests()
	{
		this.previousMinigameHelper = MockMinigameget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Yoko);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
			Mock<MockMinigameget_InstanceHelper> minigameHelper = new();
			minigameHelper.Setup(h => h.Invoke()).Returns((Minigame)null!);
			MockMinigameget_InstanceHelper.Instance = minigameHelper.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		try
		{
			MockMinigameget_InstanceHelper.Instance = this.previousMinigameHelper!;
		}
		finally
		{
			this.context.Dispose();
		}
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
	public void IsAbilityUse_WhenYashiroDisabled_ReturnsFalse()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void UseAbility_WhenYashiroDisabled_ReturnsFalse()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
	}

	[Fact]
	public void Initialize_WhenYashiroEnabled_RegistersSystemStatusAndAbilityHandler()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, YokoRole.YokoOption.UseYashiro, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<YokoYashiroSystem>(YokoYashiroSystem.Type, out _));
		Assert.IsType<YokoStatusModel>(role.Status);
		Assert.IsType<YokoAbilityHandler>(role.AbilityClass);
	}

	[Fact]
	public void IsAbilityUse_WhenYashiroEnabled_ReturnsTrue()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenYashiroEnabled_ReturnsTrueAndSetsActivePosition()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: true);

		// Act
		bool used = role.UseAbility();

		// Assert
		bool active = role.IsAbilityActive();
		Assert.True(used);
		Assert.True(active);
	}

	[Fact]
	public void CleanUp_WhenYashiroEnabled_SendsYokoYashiroSetSystemRpc()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: true);
		role.SetControlId(3);
		role.UseAbility();
		Dictionary<ExtremeSystemType, IExtremeSystemType> allSystems = (Dictionary<ExtremeSystemType, IExtremeSystemType>)typeof(ExtremeSystemTypeManager)
			.GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.YokoYashiro);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.CleanUp();

		// Assert
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UpdateExtremeSystemType,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal(
			[(byte)ExtremeSystemType.YokoYashiro, (byte)YokoYashiroSystem.Ops.Set],
			this.context.LastSentSystemBytes);
		Assert.Equal([3], this.context.LastSentSystemPackedInts);
		Assert.Equal([0.0f, 0.0f], this.context.LastSentSystemFloats);
	}

	[Fact]
	public void CleanUp_WhenYashiroDisabled_DoesNotSendRpc()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenTimerZero_DetectsNearbyEnemyAndStartsCoroutine()
	{
		// Arrange
		YokoRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, YokoRole.YokoOption.TrueInfoRate, 11);
		role.Initialize();
		var (_, impInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", new Vector3(1.0f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, impInfo.Object);
		timerField.SetValue(role, 0.0f);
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
	public void IsEnemy_WhenImpostor_ReturnsTrue()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		SingleRoleBase target = new SpecialImpostor();

		// Act
		bool result = (bool)isEnemyMethod.Invoke(role, [target])!;

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsEnemy_WhenAnotherYoko_ReturnsTrue()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		SingleRoleBase target = new YokoRole();

		// Act
		bool result = (bool)isEnemyMethod.Invoke(role, [target])!;

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsEnemy_WhenFencer_ReturnsTrue()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		SingleRoleBase target = new FencerRole();

		// Act
		bool result = (bool)isEnemyMethod.Invoke(role, [target])!;

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void IsEnemy_WhenVigilanteInIgnoreSet_ReturnsFalse()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		SingleRoleBase target = new Vigilante();

		// Act
		bool result = (bool)isEnemyMethod.Invoke(role, [target])!;

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsEnemy_WhenMissionaryInIgnoreSet_ReturnsFalse()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		SingleRoleBase target = new MissionaryRole();

		// Act
		bool result = (bool)isEnemyMethod.Invoke(role, [target])!;

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsEnemy_WhenPlainCrewmate_ReturnsFalse()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		SingleRoleBase target = new SpecialCrew();

		// Act
		bool result = (bool)isEnemyMethod.Invoke(role, [target])!;

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void ModifiedWinPlayer_WhenAliveAndCrewmateVoteWin_ReplacesAllWinnersWithYoko()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		WinnerContainer winners = createWinnerContainerWithPool(this.context.LocalPlayerInfoMock.Object);
		winners.AddPlusWinner(otherInfo.Object);

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByVote, in winners);

		// Assert
		Assert.False(winners.Contains(otherInfo.Object.PlayerName));
		Assert.True(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
		Assert.Equal((GameOverReason)RoleGameOverReason.YokoAllDeceive, ExtremeRolesPlugin.ShipState.EndReason);
	}

	[Theory]
	[InlineData(GameOverReason.CrewmatesByTask)]
	[InlineData(GameOverReason.ImpostorsBySabotage)]
	[InlineData((GameOverReason)RoleGameOverReason.AssassinationMarin)]
	[InlineData((GameOverReason)RoleGameOverReason.TeroristoTeroWithShip)]
	[InlineData((GameOverReason)RoleGameOverReason.MonikaThisGameIsMine)]
	public void ModifiedWinPlayer_WhenNonOverrideReason_DoesNotChangeWinners(GameOverReason reason)
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		WinnerContainer winners = new();
		winners.AddPlusWinner(otherInfo.Object);

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, reason, in winners);

		// Assert
		Assert.True(winners.Contains(otherInfo.Object.PlayerName));
		Assert.False(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void ModifiedWinPlayer_WhenDead_DoesNotChangeWinners()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		var (_, deadYokoInfo) = RoleTestContext.CreatePlayerMock(1, "DeadYoko", Vector3.zero, true, false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		WinnerContainer winners = createWinnerContainerWithPool(deadYokoInfo.Object);
		winners.AddPlusWinner(otherInfo.Object);

		// Act
		role.ModifiedWinPlayer(deadYokoInfo.Object, GameOverReason.CrewmatesByVote, in winners);

		// Assert
		Assert.True(winners.Contains(otherInfo.Object.PlayerName));
		Assert.False(winners.Contains(deadYokoInfo.Object.PlayerName));
	}

	[Fact]
	public void ModifiedWinPlayer_WhenDisconnected_DoesNotChangeWinners()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		var (_, discYokoInfo) = RoleTestContext.CreatePlayerMock(1, "DiscYoko", Vector3.zero, false, true);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		WinnerContainer winners = createWinnerContainerWithPool(discYokoInfo.Object);
		winners.AddPlusWinner(otherInfo.Object);

		// Act
		role.ModifiedWinPlayer(discYokoInfo.Object, GameOverReason.CrewmatesByVote, in winners);

		// Assert
		Assert.True(winners.Contains(otherInfo.Object.PlayerName));
		Assert.False(winners.Contains(discYokoInfo.Object.PlayerName));
	}

	[Fact]
	public void ModifiedWinPlayer_WhenYokoAllDeceive_AddsYokoWithoutClearingOthers()
	{
		// Arrange
		YokoRole role = createInitializedYoko(useYashiro: false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		WinnerContainer winners = createWinnerContainerWithPool(this.context.LocalPlayerInfoMock.Object);
		winners.AddPlusWinner(otherInfo.Object);

		// Act
		role.ModifiedWinPlayer(
			this.context.LocalPlayerInfoMock.Object,
			(GameOverReason)RoleGameOverReason.YokoAllDeceive,
			in winners);

		// Assert
		Assert.True(winners.Contains(otherInfo.Object.PlayerName));
		Assert.True(winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void IsSameTeam_WithSameControlId_ReturnsTrue()
	{
		// Arrange
		YokoRole self = new();
		self.SetControlId(1);

		// Act
		bool sameTeam = self.IsSameTeam(self);

		// Assert
		Assert.True(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithDifferentControlId_ReturnsFalse()
	{
		// Arrange
		YokoRole self = new();
		self.SetControlId(1);
		YokoRole other = new();
		other.SetControlId(2);

		// Act
		bool sameTeam = self.IsSameTeam(other);

		// Assert
		Assert.False(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithCrewmate_ReturnsFalse()
	{
		// Arrange
		YokoRole self = new();
		self.SetControlId(1);

		// Act
		bool sameTeam = self.IsSameTeam(new SpecialCrew());

		// Assert
		Assert.False(sameTeam);
	}

	private YokoRole createInitializedYoko(bool useYashiro)
	{
		YokoRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, YokoRole.YokoOption.UseYashiro, useYashiro ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static WinnerContainer createWinnerContainerWithPool(NetworkedPlayerInfo yokoInfo)
	{
		WinnerContainer winners = new();
		Mock<CachedPlayerData> cachedMock = new(IntPtr.Zero);
		cachedMock.SetupGet(c => c.PlayerName).Returns(yokoInfo.PlayerName);
		FieldInfo poolField = typeof(WinnerContainer).GetField("allWinnerPool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Dictionary<byte, CachedPlayerData> pool = (Dictionary<byte, CachedPlayerData>)poolField.GetValue(winners)!;
		pool[yokoInfo.PlayerId] = cachedMock.Object;
		return winners;
	}
}
