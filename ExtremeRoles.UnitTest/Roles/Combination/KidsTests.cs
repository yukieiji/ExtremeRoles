using System;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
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
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(CombinationRoleType.Kids);
			this.context.AddCachedAssetBundle(
				string.Format(ObjectPath.AssetPlace, ObjectPath.Bomb.ToLower()),
				new Mock<Sprite>(IntPtr.Zero).Object);
		}
		catch
		{
			Dispose();
			throw;
		}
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
		Assert.Contains(ExtremeRoleId.Delinquent, manager.CombGhostRole.Keys);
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
		bool beforeBlock = role.IsAssignGhostRole;

		// Act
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
		Assert.True(role.WinCheckEnable);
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
			.GetField("curAbilityType", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, Delinquent.AbilityType.SelfBomb);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Contains((byte)Delinquent.AbilityType.SelfBomb, this.context.WrittenBytes);
		Assert.True(role.WinCheckEnable);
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
		bool hasSystem = ExtremeSystemTypeManager.Instance.TryGet<WispTorchSystem>(ExtremeSystemType.WispTorch, out _);
		bool isWin = wisp.IsWin(GameOverReason.CrewmatesByVote, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.True(hasSystem);
		Assert.False(isWin);
	}

	[Theory]
	[InlineData(Delinquent.AbilityType.Scribe, true)]
	[InlineData(Delinquent.AbilityType.SelfBomb, false)]
	public void Delinquent_IsAbilityUse_HandlesAbilityModes(Delinquent.AbilityType abilityType, bool expected)
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();
		role.CreateAbility();
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Delinquent.DelinquentAbilityBehavior behavior = (Delinquent.DelinquentAbilityBehavior)role.Button!.Behavior;
		behavior.CurAbility = abilityType;

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.Equal(expected, canUse);
	}

	[Fact]
	public void Delinquent_Ability_WhenUnknownPlayer_LeavesWinCheckFalse()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> readerUnknown = new(IntPtr.Zero);
		readerUnknown.SetupSequence(r => r.ReadByte())
			.Returns((byte)Delinquent.AbilityType.SelfBomb)
			.Returns((byte)99);
		MessageReader reader = readerUnknown.Object;

		// Act
		Delinquent.Ability(ref reader);

		// Assert
		Assert.False(role.WinCheckEnable);
	}

	[Fact]
	public void Delinquent_Ability_WhenNonHost_LeavesWinCheckFalse()
	{
		// Arrange
		Kids manager = new();
		manager.CreateRoleAllOption();
		Delinquent role = Assert.IsType<Delinquent>(manager.Roles[0]);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		Mock<MessageReader> readerNonHost = new(IntPtr.Zero);
		readerNonHost.SetupSequence(r => r.ReadByte())
			.Returns((byte)Delinquent.AbilityType.SelfBomb)
			.Returns((byte)1);
		MessageReader reader = readerNonHost.Object;

		// Act
		Delinquent.Ability(ref reader);

		// Assert
		Assert.False(role.WinCheckEnable);
	}
}
