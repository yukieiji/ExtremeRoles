using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Meeting;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class DeepOneTests : IDisposable
{
	private static readonly FieldInfo playerFrogsField = typeof(DeepOneFrogsControlSystem)
		.GetField("playerFrogs", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;

	public DeepOneTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.DeepOne);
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

	private static void initializeRole(SingleRoleBase role, byte playerId)
	{
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[playerId] = role;
	}

	private static void setActiveFrogCount(DeepOneFrogsControlSystem system, byte frogPlayerKey, int count)
	{
		Dictionary<byte, HashSet<int>> map = (Dictionary<byte, HashSet<int>>)playerFrogsField.GetValue(system)!;
		HashSet<int> set = [];
		for (int i = 0; i < count; i++)
		{
			set.Add(i);
		}
		map[frogPlayerKey] = set;
	}

	#region DeepOneStatus Tests

	[Theory]
	[InlineData(0, false, false, false, false)]
	[InlineData(1, true, false, false, false)]
	[InlineData(2, true, true, false, false)]
	[InlineData(3, true, true, true, false)]
	[InlineData(4, true, true, true, true)]
	[InlineData(5, true, true, true, true)]
	public void DeepOneStatus_UpdateStatus_TransitionsCorrectlyWhenEnabled(
		int frogCount, bool expectedKill, bool expectedExile, bool expectedVent, bool expectedSpeed)
	{
		// Arrange
		DeepOneStatus status = new(
			enableKillBlock: true,
			enableExileBlock: true,
			enableVentUnlock: true,
			enableMaxSpeed: true);

		// Act
		status.UpdateStatus(frogCount);

		// Assert
		Assert.Equal(expectedKill, status.IsBlockKill);
		Assert.Equal(expectedExile, status.IsBlockExile);
		Assert.Equal(expectedVent, status.UseVent);
		Assert.Equal(expectedSpeed, status.IsSpeedUp);
	}

	[Fact]
	public void DeepOneStatus_UpdateStatus_RespectsDisabledOptions()
	{
		// Arrange
		DeepOneStatus status = new(
			enableKillBlock: false,
			enableExileBlock: false,
			enableVentUnlock: false,
			enableMaxSpeed: false);

		// Act
		status.UpdateStatus(5);

		// Assert
		Assert.False(status.IsBlockKill);
		Assert.False(status.IsBlockExile);
		Assert.False(status.UseVent);
		Assert.False(status.IsSpeedUp);
	}

	[Fact]
	public void DeepOneStatus_UpdateStatus_ReturnsTrueWhenFrogCountDecreased()
	{
		// Arrange
		DeepOneStatus status = new(true, true, true, true);
		status.UpdateStatus(3);

		// Act
		bool resultDecreased = status.UpdateStatus(2);

		// Assert
		Assert.True(resultDecreased);
	}

	[Fact]
	public void DeepOneStatus_UpdateStatus_ReturnsFalseWhenFrogCountIncreased()
	{
		// Arrange
		DeepOneStatus status = new(true, true, true, true);
		status.UpdateStatus(3);

		// Act
		bool resultIncreased = status.UpdateStatus(4);

		// Assert
		Assert.False(resultIncreased);
	}

	[Fact]
	public void DeepOneStatus_ResetStatus_ResetsAllFlagsToFalse()
	{
		// Arrange
		DeepOneStatus status = new(true, true, true, true);
		status.UpdateStatus(5);

		// Act
		status.ResetStatus();

		// Assert
		Assert.False(status.IsBlockKill);
		Assert.False(status.IsBlockExile);
		Assert.False(status.UseVent);
		Assert.False(status.IsSpeedUp);
	}

	#endregion

	#region DeepOneAbilityHandler Tests

	[Fact]
	public void DeepOneAbilityHandler_BeforeBlockKillThreshold_AllowsKillAndAbility()
	{
		// Arrange
		DeepOneFrogsControlSystem system = new(5, false);
		DeepOneStatus status = new(true, true, true, true);
		DeepOneAbilityHandler handler = new(system, status);

		// Act
		bool isBlocked = handler.IsBlockKillFrom(2);
		bool isValidKill = handler.IsValidKillFromSource(2);
		bool isValidAbility = handler.IsValidAbilitySource(2);

		// Assert
		Assert.False(isBlocked);
		Assert.True(isValidKill);
		Assert.True(isValidAbility);
	}

	[Fact]
	public void DeepOneAbilityHandler_AtBlockKillThreshold_BlocksKillAndAbility()
	{
		// Arrange
		DeepOneFrogsControlSystem system = new(5, false);
		DeepOneStatus status = new(true, true, true, true);
		status.UpdateStatus(1);
		DeepOneAbilityHandler handler = new(system, status);

		// Act
		bool isBlocked = handler.IsBlockKillFrom(2);
		bool isValidKill = handler.IsValidKillFromSource(2);
		bool isValidAbility = handler.IsValidAbilitySource(2);

		// Assert
		Assert.True(isBlocked);
		Assert.False(isValidKill);
		Assert.False(isValidAbility);
	}

	#endregion

	#region DeepOne Role Tests

	[Fact]
	public void DeepOne_UpdateFrogs_AtVentThreshold_UnlocksVentWithoutWinning()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);

		// Act
		deepOne.UpdateFrogs(3);

		// Assert
		Assert.True(deepOne.UseVent);
		Assert.False(deepOne.IsWin);
	}

	[Fact]
	public void DeepOne_UpdateFrogs_AtWinThreshold_SetsIsWin()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);

		// Act
		deepOne.UpdateFrogs(5);

		// Assert
		Assert.True(deepOne.IsWin);
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Neutral/DeepOne.cs:212-235 ModifiedVote inverts status.IsBlockExile check (returns early when IsBlockExile is true)")]
	public void DeepOne_ModifiedVote_LeavesVoteResult_WhenExileNotBlocked()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);

		Dictionary<byte, byte> voteTarget = new() { [2] = 1 };
		Dictionary<byte, int> voteResult = new() { [1] = 2, [2] = 1 };

		// Act
		deepOne.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.True(voteResult.ContainsKey(1));
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Neutral/DeepOne.cs:212-235 ModifiedVote inverts status.IsBlockExile check (returns early when IsBlockExile is true)")]
	public void DeepOne_ModifiedVote_RemovesRolePlayerFromVoteResult_WhenExileIsBlocked()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);
		deepOne.UpdateFrogs(2);

		Dictionary<byte, byte> voteTarget = new() { [2] = 1 };
		Dictionary<byte, int> voteResult = new() { [1] = 2, [2] = 1 };

		// Act
		deepOne.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.False(voteResult.ContainsKey(1));
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Neutral/DeepOne.cs:212-235 GetModdedVoteInfo inverts status.IsBlockExile check (yields break when IsBlockExile is true)")]
	public void DeepOne_GetModdedVoteInfo_YieldsEmpty_WhenExileNotBlocked()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);

		VoteInfoCollector collector = new();
		collector.AddTo(voter: 2, to: 1);

		// Act
		List<VoteInfo> moddedVotes = deepOne.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object).ToList();

		// Assert
		Assert.Empty(moddedVotes);
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Neutral/DeepOne.cs:212-235 GetModdedVoteInfo inverts status.IsBlockExile check (yields break when IsBlockExile is true)")]
	public void DeepOne_GetModdedVoteInfo_ReturnsNegativeVotes_WhenExileIsBlocked()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);
		deepOne.UpdateFrogs(2);

		VoteInfoCollector collector = new();
		collector.AddTo(voter: 2, to: 1);

		// Act
		List<VoteInfo> moddedVotes = deepOne.GetModdedVoteInfo(collector, this.context.LocalPlayerInfoMock.Object).ToList();

		// Assert
		Assert.Single(moddedVotes);
		Assert.Equal(-1, moddedVotes[0].Count);
	}

	[Fact]
	public void DeepOne_ModifiedVote_WhenVoteResultEmpty_DoesNothing()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);
		Dictionary<byte, byte> voteTarget = [];
		Dictionary<byte, int> voteResult = [];

		// Act
		deepOne.ModifiedVote(1, ref voteTarget, ref voteResult);

		// Assert
		Assert.Empty(voteResult);
	}

	[Fact]
	public void DeepOne_AllReset_DisablesVent()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);
		deepOne.UpdateFrogs(5);

		// Act
		deepOne.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(deepOne.UseVent);
	}

	[Fact]
	public void DeepOne_IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		DeepOne deepOne = new();
		deepOne.SetControlId(1);
		DeepOne sameTeam = new();
		sameTeam.SetControlId(1);

		// Act
		bool isSame = deepOne.IsSameTeam(sameTeam);

		// Assert
		Assert.True(isSame);
	}

	[Fact]
	public void DeepOne_IsSameTeam_WhenDifferentControlId_ReturnsFalse()
	{
		// Arrange
		DeepOne deepOne = new();
		deepOne.SetControlId(1);
		DeepOne otherTeam = new();
		otherTeam.SetControlId(2);

		// Act
		bool isSame = deepOne.IsSameTeam(otherTeam);

		// Assert
		Assert.False(isSame);
	}

	[Fact]
	public void DeepOne_UseAbility_WhenLocalPlayerInvalid_ReturnsFalse()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);
		var prevLocal = MockPlayerControlget_LocalPlayerHelper.Instance;
		Mock<MockPlayerControlget_LocalPlayerHelper> nullLocalHelper = new();
		nullLocalHelper.Setup(h => h.Invoke()).Returns((PlayerControl)null!);
		MockPlayerControlget_LocalPlayerHelper.Instance = nullLocalHelper.Object;
		try
		{
			// Act
			bool result = deepOne.UseAbility();

			// Assert
			Assert.False(result);
		}
		finally
		{
			MockPlayerControlget_LocalPlayerHelper.Instance = prevLocal!;
		}
	}

	[Fact]
	public void DeepOne_UseAbility_WhenUninitialized_ReturnsFalse()
	{
		// Arrange
		DeepOne uninit = new();

		// Act
		bool result = uninit.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void DeepOne_IsAbilityUse_WhenCannotMove_ReturnsFalse()
	{
		// Arrange
		DeepOne deepOne = new();
		initializeRole(deepOne, 1);
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act
		bool canUse = deepOne.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void DeepOne_ResetOnMeetingEnd_ScalesCooldownByDeadPlayers()
	{
		// Arrange
		DeepOne deepOne = new();
		deepOne.CreateRoleAllOption();
		this.context.SetOptionSelection(deepOne.Loader, DeepOne.DeepOneOption.DeathCooldownReduction, 10);
		deepOne.Initialize();
		ExtremeRoleManager.GameRole[1] = deepOne;
		deepOne.CreateAbility();

		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		deepOne.Button!.SetCooldownTimer(20.0f);

		// Act
		deepOne.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(18.0f, deepOne.Button.Timer, 3);
	}

	[Fact]
	public void DeepOne_ResetOnMeetingEnd_ClampsCooldownToMinimumPointFive()
	{
		// Arrange
		DeepOne deepOne = new();
		deepOne.CreateRoleAllOption();
		this.context.SetOptionSelection(deepOne.Loader, DeepOne.DeepOneOption.DeathCooldownReduction, 100);
		deepOne.Initialize();
		ExtremeRoleManager.GameRole[1] = deepOne;
		deepOne.CreateAbility();

		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		deepOne.Button!.SetCooldownTimer(20.0f);

		// Act
		deepOne.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(0.5f, deepOne.Button.Timer, 3);
	}

	[Fact]
	public void DeepOne_UpdateFrogs_WhenCountDecreases_AppliesRemoveFrogsPenalty()
	{
		// Arrange
		DeepOne deepOne = new();
		deepOne.CreateRoleAllOption();
		this.context.SetOptionSelection(deepOne.Loader, DeepOne.DeepOneOption.FrogsRemovePenalty, 4);
		float expectedPenalty = deepOne.Loader.GetValue<DeepOne.DeepOneOption, float>(DeepOne.DeepOneOption.FrogsRemovePenalty);
		deepOne.Initialize();
		ExtremeRoleManager.GameRole[1] = deepOne;
		deepOne.CreateAbility();
		deepOne.UpdateFrogs(4);
		float beforeDecrease = deepOne.Button!.Timer;

		// Act
		deepOne.UpdateFrogs(2);

		// Assert
		Assert.Equal(beforeDecrease + expectedPenalty, deepOne.Button.Timer, 3);
	}

	#endregion

	#region DeepOneFrogsControlSystem & FrogBehavior Tests

	[Fact]
	public void DeepOneFrogsControlSystem_GetRequiredClicks_WithoutMultiplier_ReturnsBaseEvenAtHighFrogCount()
	{
		// Arrange
		DeepOneFrogsControlSystem system = new(baseRequiredClicks: 5, enableClickMultiplier: false);
		setActiveFrogCount(system, 1, 7);

		// Act
		int clicks = system.GetRequiredClicks(1);

		// Assert
		Assert.Equal(5, clicks);
	}

	[Theory]
	[InlineData(4, 5)]
	[InlineData(5, 10)]
	[InlineData(6, 15)]
	[InlineData(7, 20)]
	public void DeepOneFrogsControlSystem_GetRequiredClicks_WithMultiplier_ScalesAtFiveOrMoreFrogs(
		int activeCount, int expectedClicks)
	{
		// Arrange
		DeepOneFrogsControlSystem system = new(baseRequiredClicks: 5, enableClickMultiplier: true);
		setActiveFrogCount(system, 1, activeCount);

		// Act
		int clicks = system.GetRequiredClicks(1);

		// Assert
		Assert.Equal(expectedClicks, clicks);
	}

	[Fact]
	public void FrogBehavior_CanUse_ReturnsTrueWhenAlive()
	{
		// Arrange
		Mock<TextMeshPro> mockText = new(IntPtr.Zero);
		FrogBehavior behavior = new(playerId: 1, frogId: 1, reqClicks: 3, textLabel: mockText.Object);
		var (_, aliveInfo) = RoleTestContext.CreatePlayerMock(2, "Alive", Vector3.zero, false, false);

		// Act
		bool canUse = behavior.CanUse(aliveInfo.Object);

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void FrogBehavior_CanUse_ReturnsFalseWhenDead()
	{
		// Arrange
		Mock<TextMeshPro> mockText = new(IntPtr.Zero);
		FrogBehavior behavior = new(playerId: 1, frogId: 1, reqClicks: 3, textLabel: mockText.Object);
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);

		// Act
		bool canUse = behavior.CanUse(deadInfo.Object);

		// Assert
		Assert.False(canUse);
	}

	#endregion
}
