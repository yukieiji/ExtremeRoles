using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Performance;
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
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.JesterOutburst);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			attachDummyPhysics(this.context.LocalPlayerMock);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockRoleBehaviourGetTempPlayerListHelper.Instance = this.previousGetTempPlayerListHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void Initialize_ConfiguresUseSabotageAndRoleId()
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
	public void IsAbilityUse_WhenNoTargetInRange_ReturnsFalse()
	{
		// Arrange
		Jester role = createInitializedJester();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);

		// Act
		bool noTarget = role.IsAbilityUse();

		// Assert
		Assert.False(noTarget);
	}

	[Fact]
	public void IsAbilityUse_WhenTargetInRange_ReturnsTrue()
	{
		// Arrange
		Jester role = createInitializedJester();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_AfterIsAbilityUse_ReturnsTrue()
	{
		// Arrange
		Jester role = createInitializedJester();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.IsAbilityUse();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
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
		PlayerCache.AddPlayerControl(victim.Object);
		this.context.ResetRpcBuffers();

		// Act
		Jester.OutburstKill(1, 3);

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)1, this.context.WrittenBytes[0]);
		Assert.Equal((byte)3, this.context.WrittenBytes[1]);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				It.IsAny<Hazel.SendOption>(),
				It.IsAny<int>()),
			Times.Once);
	}

	[Fact]
	public void CleanUp_WhenOutburstTargetIsAliveKiller_AndVictimInRange_SendsOutburstRpc()
	{
		// Arrange
		Jester role = createInitializedJester();
		var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", new Vector3(0.2f, 0f, 0f), false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, false, false);
		attachDummyPhysics(killer);
		attachDummyPhysics(victim);
		setupKillerRoleRange(killerInfo, victim.Object);

		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		PlayerCache.AddPlayerControl(killer.Object);
		PlayerCache.AddPlayerControl(victim.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, killer.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, killerInfo.Object);
		role.IsAbilityUse();
		role.UseAbility();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)2, this.context.WrittenBytes[0]);
		Assert.Equal((byte)3, this.context.WrittenBytes[1]);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.JesterOutburstKill,
				It.IsAny<Hazel.SendOption>(),
				It.IsAny<int>()),
			Times.Once);
	}

	[Fact]
	public void CleanUp_WhenTargetCannotKill_DoesNotSendRpc()
	{
		// Arrange
		Jester role = createInitializedJester();
		var (crew, crewInfo) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, crew.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, crewInfo.Object);
		role.IsAbilityUse();
		role.UseAbility();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void CleanUp_WhenKillTargetIsLocalPlayer_DoesNotSendRpc()
	{
		// Arrange
		Jester role = createInitializedJester();
		var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(2, "Imp", new Vector3(0.2f, 0f, 0f), false, false);
		attachDummyPhysics(killer);
		setupKillerRoleRange(killerInfo, this.context.LocalPlayerMock.Object);

		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		PlayerCache.AddPlayerControl(killer.Object);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, killer.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, killerInfo.Object);
		role.IsAbilityUse();
		role.UseAbility();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		Jester self = createInitializedJester();
		self.SetControlId(1);

		// Act
		bool same = self.IsSameTeam(self);

		// Assert
		Assert.True(same);
	}

	[Fact]
	public void IsSameTeam_WhenDifferentControlId_ReturnsFalse()
	{
		// Arrange
		Jester self = createInitializedJester();
		self.SetControlId(1);
		Jester other = createInitializedJester();
		other.SetControlId(2);

		// Act
		bool diff = self.IsSameTeam(other);

		// Assert
		Assert.False(diff);
	}

	private static void setupKillerRoleRange(Mock<NetworkedPlayerInfo> killerInfo, PlayerControl target)
	{
		Mock<RoleBehaviour> killerRoleBehaviour = new(IntPtr.Zero);
		killerRoleBehaviour
			.Setup(r => r.GetPlayersInAbilityRangeSorted(It.IsAny<Il2CppSystem.Collections.Generic.List<PlayerControl>>()))
			.Returns(RoleTestContext.CreateIl2CppListMock(target).Object);
		killerInfo.SetupGet(d => d.Role).Returns(killerRoleBehaviour.Object);
		Mock<MockRoleBehaviourGetTempPlayerListHelper> tempListHelper = new();
		tempListHelper
			.Setup(h => h.Invoke())
			.Returns(RoleTestContext.CreateIl2CppListMock(target).Object);
		MockRoleBehaviourGetTempPlayerListHelper.Instance = tempListHelper.Object;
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
