using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SmasherTests : IDisposable
{
	private static readonly FieldInfo targetPlayerIdField = typeof(Smasher)
		.GetField("targetPlayerId", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockRoleBehaviourGetTempPlayerListHelper? previousGetTempPlayerListHelper;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];

	public SmasherTests()
	{
		this.previousGetTempPlayerListHelper = MockRoleBehaviourGetTempPlayerListHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			RoleState.Reset();
			attachDummyPhysics(this.context.LocalPlayerMock);
			setTempPlayerList();
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		RoleState.Reset();
		MockRoleBehaviourGetTempPlayerListHelper.Instance = this.previousGetTempPlayerListHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Smasher);
		Smasher role = createInitializedSmasher();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(4.0f, role.Loader.GetValue<Smasher.SmasherOption, float>(Smasher.SmasherOption.SmashPenaltyKillCool), 1);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenNoTargetInKillRange_ReturnsFalse()
	{
		// Arrange
		Smasher role = createInitializedSmasher();
		this.context.LocalRoleBehaviourMock
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock<PlayerControl>().Object);

		// Act
		bool hasTarget = role.IsAbilityUse();

		// Assert
		Assert.False(hasTarget);
		Assert.Equal(byte.MaxValue, (byte)targetPlayerIdField.GetValue(role)!);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetInKillRange_ReturnsTrueAndCapturesTargetId()
	{
		// Arrange
		Smasher role = createInitializedSmasher();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		this.context.LocalRoleBehaviourMock
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock(victim.Object).Object);

		// Act
		bool hasTarget = role.IsAbilityUse();

		// Assert
		Assert.True(hasTarget);
		Assert.Equal((byte)2, (byte)targetPlayerIdField.GetValue(role)!);
	}

	[Fact]
	public void UseAbility_WhenValidTarget_SendsMurderRpcAndAppliesKillCoolOffset()
	{
		// Arrange
		RoleState.Reset();
		Smasher role = createInitializedSmasher(penaltyIndex: 8);
		ExtremeRoleManager.GameRole[1] = role;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		attachDummyPhysics(victim);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(victim.Object);
		role.KillCoolTime = 20.0f;
		targetPlayerIdField.SetValue(role, (byte)2);
		this.context.LocalPlayerMock.Object.killTimer = 12.5f;
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		bool hasOtherKillCool = role.TryGetKillCool(out float effectiveKillCool);
		Assert.True(used);
		Assert.True(hasOtherKillCool);
		Assert.Equal(24.0f, effectiveKillCool, 2);
		Assert.Equal(12.5f, this.context.LocalPlayerMock.Object.killTimer, 2);
		Assert.Equal([(byte)RPCOperator.Command.UncheckedMurderPlayer], this.rpcCommands);
		Assert.Equal([(byte)1, (byte)2, byte.MaxValue], this.rpcBytes);
	}

	[Fact]
	public void UseAbility_WhenPenaltyZero_DoesNotEnableOtherKillCool()
	{
		// Arrange
		RoleState.Reset();
		Smasher role = createInitializedSmasher(penaltyIndex: 0);
		ExtremeRoleManager.GameRole[1] = role;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		attachDummyPhysics(victim);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(victim.Object);
		role.KillCoolTime = 20.0f;
		targetPlayerIdField.SetValue(role, (byte)2);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		bool hasOtherKillCool = role.TryGetKillCool(out float effectiveKillCool);
		Assert.True(used);
		Assert.False(hasOtherKillCool);
		Assert.Equal(20.0f, effectiveKillCool, 2);
	}

	[Fact]
	public void UseAbility_WhenBlockedToBodyguard_PreservesKillTimerAndAppliesPenalty()
	{
		// Arrange
		RoleState.Reset();
		Smasher role = createInitializedSmasher(penaltyIndex: 8);
		ExtremeRoleManager.GameRole[1] = role;
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		var (bg, bgInfo) = RoleTestContext.CreatePlayerMock(4, "BodyGuard", Vector3.zero, false, false);
		attachDummyPhysics(victim);
		attachDummyPhysics(bg);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[4] = new BodyGuard();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, victimInfo.Object, bgInfo.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, victim.Object, bg.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(victim.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(bg.Object);
		featBodyGuardShield(bodyGuardId: 4, targetId: 2);
		role.KillCoolTime = 20.0f;
		targetPlayerIdField.SetValue(role, (byte)2);
		this.context.LocalPlayerMock.Object.killTimer = 12.5f;
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		bool hasOtherKillCool = role.TryGetKillCool(out float effectiveKillCool);
		Assert.True(used);
		Assert.True(hasOtherKillCool);
		Assert.Equal(24.0f, effectiveKillCool, 2);
		Assert.Equal(12.5f, this.context.LocalPlayerMock.Object.killTimer, 2);
		Assert.Equal([(byte)RPCOperator.Command.BodyGuardAbility], this.rpcCommands);
		Assert.Equal([(byte)BodyGuard.BodyGuardRpcOps.CoverDead, (byte)1, (byte)2, (byte)4], this.rpcBytes);
	}

	[Fact]
	public void UseAbility_WhenKillerCannotMove_ReturnsFalseAndSendsNoRpc()
	{
		// Arrange
		Smasher role = createInitializedSmasher();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);
		this.rpcCommands.Clear();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void UseAbility_WhenKillerIsDead_ReturnsFalseAndSendsNoRpc()
	{
		// Arrange
		Smasher role = createInitializedSmasher();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerInfoMock.SetupGet(i => i.IsDead).Returns(true);
		this.rpcCommands.Clear();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void UseAbility_WhenTargetInvalid_ReturnsFalseAndSendsNoRpc()
	{
		// Arrange
		Smasher role = createInitializedSmasher();
		ExtremeRoleManager.GameRole[1] = role;
		targetPlayerIdField.SetValue(role, byte.MaxValue);
		this.rpcCommands.Clear();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
		Assert.Empty(this.rpcCommands);
	}

	private Smasher createInitializedSmasher(int penaltyIndex = 8)
	{
		Smasher role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Smasher.SmasherOption.SmashPenaltyKillCool, penaltyIndex);
		role.Initialize();
		return role;
	}

	private static void setTempPlayerList(params PlayerControl[] players)
	{
		Mock<MockRoleBehaviourGetTempPlayerListHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(RoleTestContext.CreateIl2CppListMock(players).Object);
		MockRoleBehaviourGetTempPlayerListHelper.Instance = helper.Object;
	}

	private static void featBodyGuardShield(byte bodyGuardId, byte targetId)
	{
		Mock<MessageReader> readerMock = new();
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)BodyGuard.BodyGuardRpcOps.FeatShield)
			.Returns(bodyGuardId)
			.Returns(targetId);
		MessageReader reader = readerMock.Object;
		BodyGuard.Ability(ref reader);
	}

	private static void attachDummyPhysics(Mock<PlayerControl> playerMock)
	{
		Mock<PlayerPhysics> physicsMock = new(IntPtr.Zero);
		Mock<PlayerAnimations> animMock = new(IntPtr.Zero);
		animMock.Setup(a => a.IsPlayingAnyLadderAnimation()).Returns(false);
		animMock.Setup(a => a.IsPlayingEnterVentAnimation()).Returns(false);
		physicsMock.SetupGet(p => p.Animations).Returns(animMock.Object);
		playerMock.SetupGet(p => p.MyPhysics).Returns(physicsMock.Object);
	}
}
