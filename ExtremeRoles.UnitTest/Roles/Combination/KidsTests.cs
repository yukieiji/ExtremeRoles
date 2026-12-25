using System;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class KidsTests : IDisposable
{
	private readonly RoleTestContext context;

	public KidsTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(CombinationRoleType.Kids);
		this.context.AddCachedAssetBundle(
			string.Format(ObjectPath.AssetPlace, ObjectPath.Bomb.ToLower()),
			new Mock<Sprite>(IntPtr.Zero).Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void Kids_CreateOption_ContainsDelinquentRoleAndWispGhostRole()
	{
		// Arrange
		Kids manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Delinquent);
		Assert.True(manager.CombGhostRole.ContainsKey(ExtremeRoleId.Delinquent));
	}

	[Fact]
	public void Delinquent_CreateAbility_CreatesScribeAndSelfBombButton()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Delinquent.DelinquentAbilityBehavior behavior = Assert.IsType<Delinquent.DelinquentAbilityBehavior>(role.Button.Behavior);
		Assert.Equal(Delinquent.AbilityType.Scribe, behavior.CurAbility);
		Assert.Equal(7, behavior.AbilityCount);
	}

	[Fact]
	public void Delinquent_BlockWispAssign_DisablesIsAssignGhostRole()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();

		// Act
		bool beforeBlock = role.IsAssignGhostRole;
		role.BlockWispAssign();
		bool afterBlock = role.IsAssignGhostRole;

		// Assert
		Assert.True(beforeBlock);
		Assert.False(afterBlock);
	}

	[Fact]
	public void Delinquent_AbilitySelfBombRpc_MarksWinCheckOnHost()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Delinquent.AbilityType.SelfBomb)
			.Returns((byte)1);
		MessageReader reader = readerMock.Object;

		// Act
		Delinquent.Ability(ref reader);

		// Assert
		bool isWinCheck = (bool)typeof(Delinquent)
			.GetField("isWinCheck", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role)!;
		Assert.True(isWinCheck);
	}

	[Fact]
	public void Delinquent_UseAbilitySelfBomb_SendsRpcAndSetsWinCheck()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();
		typeof(Delinquent)
			.GetField("curAbilityType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, Delinquent.AbilityType.SelfBomb);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Contains((byte)Delinquent.AbilityType.SelfBomb, this.context.WrittenBytes);
		bool isWinCheck = (bool)typeof(Delinquent)
			.GetField("isWinCheck", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role)!;
		Assert.True(isWinCheck);
	}

	[Fact]
	public void Kids_InitializeGhostRole_SetsWispWinPlayerNumAndRegistersSystem()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent delinquent = Assert.IsType<Delinquent>(manager.Roles[0]);
		Wisp wisp = Assert.IsType<Wisp>(manager.CombGhostRole[ExtremeRoleId.Delinquent]);
		delinquent.Initialize();
		wisp.Initialize();
		var (_, alive1) = RoleTestContext.CreatePlayerMock(2, "Alive1", Vector3.zero, false, false);
		var (_, alive2) = RoleTestContext.CreatePlayerMock(3, "Alive2", Vector3.zero, false, false);
		var (_, dead) = RoleTestContext.CreatePlayerMock(4, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, alive1.Object, alive2.Object, dead.Object);

		// Act
		manager.InitializeGhostRole(1, wisp, delinquent);

		// Assert
		bool hasSystem = ExtremeSystemTypeManager.Instance.TryGet<ExtremeRoles.Module.SystemType.Roles.WispTorchSystem>(ExtremeSystemType.WispTorch, out _);
		Assert.True(hasSystem);
		Assert.False(wisp.IsWin(GameOverReason.CrewmatesByVote, this.context.LocalPlayerInfoMock.Object));
	}

	[Fact]
	public void Delinquent_IsAbilityUse_HandlesScribeAndSelfBombModes()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();
		role.CreateAbility();
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Assert.NotNull(role.Button);
		Delinquent.DelinquentAbilityBehavior behavior = Assert.IsType<Delinquent.DelinquentAbilityBehavior>(role.Button.Behavior);

		// Act (Scribe)
		behavior.CurAbility = Delinquent.AbilityType.Scribe;
		bool canUseScribe = role.IsAbilityUse();

		// Act (SelfBomb with no players in range)
		behavior.CurAbility = Delinquent.AbilityType.SelfBomb;
		bool canUseBomb = role.IsAbilityUse();

		// Assert
		Assert.True(canUseScribe);
		Assert.False(canUseBomb);
	}

	[Fact]
	public void Wisp_CreateAbility_SetAbilityNum_AndGetFullDescription_WorkWithAssetBundle()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Wisp wisp = Assert.IsType<Wisp>(manager.CombGhostRole[ExtremeRoleId.Delinquent]);
		wisp.Initialize();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);

		// Act
		wisp.CreateAbility();
		wisp.SetAbilityNum(2);
		string desc = wisp.GetFullDescription();

		// Assert
		Assert.NotNull(wisp.Button);
		var behavior = Assert.IsType<ExtremeRoles.Module.Ability.Behavior.Interface.ICountBehavior>(wisp.Button.Behavior, exactMatch: false);
		Assert.Equal(3, behavior.AbilityCount);
		Assert.Contains("WispFullDescription", desc);
	}

	[Fact]
	public void Wisp_UseAbility_SendsSetTorchSystemUpdate()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Wisp wisp = Assert.IsType<Wisp>(manager.CombGhostRole[ExtremeRoleId.Delinquent]);
		wisp.Initialize();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		wisp.CreateAbility();
		this.context.ResetRpcBuffers();
		var useMethod = typeof(Wisp).GetMethod("UseAbility", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

		// Act
		useMethod.Invoke(wisp, [null]);

		// Assert
		Assert.NotEmpty(this.context.LastSentSystemBytes);
	}

	[Fact]
	public void Delinquent_Ability_WhenUnknownRoleOrNonHost_LeavesWinCheckFalse()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);

		Mock<MessageReader> readerUnknown = new(IntPtr.Zero);
		readerUnknown.SetupSequence(r => r.ReadByte()).Returns((byte)Delinquent.AbilityType.SelfBomb).Returns((byte)99);
		MessageReader ru = readerUnknown.Object;

		Mock<MessageReader> readerNonHost = new(IntPtr.Zero);
		readerNonHost.SetupSequence(r => r.ReadByte()).Returns((byte)Delinquent.AbilityType.SelfBomb).Returns((byte)1);
		MessageReader rn = readerNonHost.Object;

		// Act
		Delinquent.Ability(ref ru);
		Delinquent.Ability(ref rn);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		bool isWinCheck = (bool)typeof(Delinquent)
			.GetField("isWinCheck", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role)!;
		Assert.False(isWinCheck);
	}
}
