using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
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

	public SmasherTests()
	{
		this.previousGetTempPlayerListHelper = MockRoleBehaviourGetTempPlayerListHelper.Instance;
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		attachDummyPhysics(this.context.LocalPlayerMock);
		setTempPlayerList();
	}

	public void Dispose()
	{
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
	public void IsAbilityUse_ReturnsTrueOnlyWhenTargetInKillRange()
	{
		// Arrange
		Smasher role = createInitializedSmasher();
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act - no target in range
		this.context.LocalRoleBehaviourMock
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock<PlayerControl>().Object);
		bool noTarget = role.IsAbilityUse();

		// Act - target in range
		this.context.LocalRoleBehaviourMock
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock(victim.Object).Object);
		bool hasTarget = role.IsAbilityUse();

		// Assert
		Assert.False(noTarget);
		Assert.True(hasTarget);
		Assert.Equal((byte)2, (byte)targetPlayerIdField.GetValue(role)!);
	}

	[Fact]
	public void UseAbility_WhenValidTarget_SendsMurderRpcAndAppliesPenalty()
	{
		// Arrange
		Smasher role = createInitializedSmasher(penaltyIndex: 8);
		ExtremeRoleManager.GameRole[1] = role;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		attachDummyPhysics(victim);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(victim.Object);
		targetPlayerIdField.SetValue(role, (byte)2);
		this.context.LocalPlayerMock.Object.killTimer = 12.5f;
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(used);
		Assert.True(role.HasOtherKillCool);
		Assert.Equal(12.5f, this.context.LocalPlayerMock.Object.killTimer, 2);
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)2, this.context.WrittenBytes);
	}

	[Fact]
	public void UseAbility_WhenPenaltyZero_DoesNotEnableOtherKillCool()
	{
		// Arrange
		Smasher role = createInitializedSmasher(penaltyIndex: 0);
		ExtremeRoleManager.GameRole[1] = role;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		attachDummyPhysics(victim);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(victim.Object);
		targetPlayerIdField.SetValue(role, (byte)2);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.False(role.HasOtherKillCool);
	}

	[Fact]
	public void UseAbility_WhenKillerCannotMoveOrTargetInvalid_ReturnsFalse()
	{
		// Arrange
		Smasher role = createInitializedSmasher();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(false);

		// Act - cannot move
		bool immovableResult = role.UseAbility();

		// Act - target not found
		this.context.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);
		targetPlayerIdField.SetValue(role, byte.MaxValue);
		bool invalidTargetResult = role.UseAbility();

		// Assert
		Assert.False(immovableResult);
		Assert.False(invalidTargetResult);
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
