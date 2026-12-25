using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class JesterTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockRoleBehaviourGetTempPlayerListHelper? previousGetTempPlayerListHelper;

	public JesterTests()
	{
		this.previousGetTempPlayerListHelper = MockRoleBehaviourGetTempPlayerListHelper.Instance;
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.JesterOutburst);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		attachDummyPhysics(this.context.LocalPlayerMock);
	}

	public void Dispose()
	{
		MockRoleBehaviourGetTempPlayerListHelper.Instance = this.previousGetTempPlayerListHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_ConfigureUseSabotageAndDistance()
	{
		// Arrange
		Jester role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Jester.JesterOption.UseSabotage, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.UseSabotage);
		Assert.Equal(ExtremeRoleId.Jester, role.Core.Id);
	}

	[Fact]
	public void CreateAbility_CreatesActivatingCountButton()
	{
		// Arrange
		Jester role = createInitializedJester();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void ExiledAction_SetsIsWinTrue()
	{
		// Arrange
		Jester role = createInitializedJester();

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsWin);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_SelectTargetWhenInRange()
	{
		// Arrange
		Jester role = createInitializedJester();

		// Act
		bool noTarget = role.IsAbilityUse();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		typeof(Jester)
			.GetField("tmpTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, p2.Object);
		bool used = role.UseAbility();

		// Assert
		Assert.False(noTarget);
		Assert.True(used);
		Assert.Same(p2.Object, typeof(Jester)
			.GetField("outburstTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.GetValue(role));
	}

	[Fact]
	public void OutburstKill_WhenTargetIsNotLocalPlayer_DoesNotSendRpc()
	{
		// Arrange
		this.context.ResetRpcBuffers();

		// Act
		Jester.OutburstKill(2, 3);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void OutburstKill_WhenLocalPlayerCanKill_SendsMurderRpc()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, false, false);
		attachDummyPhysics(victim);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(victim.Object);
		this.context.ResetRpcBuffers();

		// Act
		Jester.OutburstKill(1, 3);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)3, this.context.WrittenBytes);
	}

	[Fact]
	public void CleanUp_WhenOutburstTargetIsAliveKiller_AndVictimInRange_SendsOutburstRpc()
	{
		// Arrange
		Jester role = createInitializedJester();
		var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, false, false);
		attachDummyPhysics(killer);
		attachDummyPhysics(victim);
		Mock<RoleBehaviour> killerRoleBehaviour = new(IntPtr.Zero);
		killerRoleBehaviour
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock(victim.Object).Object);
		killerInfo.SetupGet(d => d.Role).Returns(killerRoleBehaviour.Object);
		Mock<MockRoleBehaviourGetTempPlayerListHelper> tempListHelper = new();
		tempListHelper
			.Setup(h => h.Invoke())
			.Returns(RoleTestContext.CreateIl2CppListMock(victim.Object).Object);
		MockRoleBehaviourGetTempPlayerListHelper.Instance = tempListHelper.Object;

		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(killer.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(victim.Object);
		typeof(Jester)
			.GetField("outburstTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, killer.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)2, this.context.WrittenBytes);
		Assert.Contains((byte)3, this.context.WrittenBytes);
	}

	[Fact]
	public void CleanUp_WhenTargetCannotKillOrIsLocalPlayer_DoesNotSendRpc()
	{
		// Arrange
		Jester role = createInitializedJester();
		var (crew, _) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		typeof(Jester)
			.GetField("outburstTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, crew.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void IsSameTeam_UsesNeutralSameTeam()
	{
		// Arrange
		Jester self = createInitializedJester();
		self.SetControlId(1);
		Jester other = createInitializedJester();
		other.SetControlId(2);

		// Act
		bool same = self.IsSameTeam(self);
		bool diff = self.IsSameTeam(other);

		// Assert
		Assert.True(same);
		Assert.False(diff);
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

	private static Jester createInitializedJester()
	{
		Jester role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
