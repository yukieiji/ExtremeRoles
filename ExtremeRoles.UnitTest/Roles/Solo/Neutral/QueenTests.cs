using System;

using AmongUs.GameOptions;
using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;
using ExtremeRoles.Roles.Solo.Neutral.Queen;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class QueenTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockDestroyableSingletonget_InstanceHelper<RoleManager>? previousRoleManagerHelper;

	public QueenTests()
	{
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedSprite(ObjectPath.QueenCharm);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);

			Mock<RoleManager> roleMgr = new(IntPtr.Zero);
			Mock<MockDestroyableSingletonget_InstanceHelper<RoleManager>> roleMgrHelper = new();
			roleMgrHelper.Setup(h => h.Invoke()).Returns(roleMgr.Object);
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = roleMgrHelper.Object;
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
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Queen);
		QueenRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal("<b>Ⓠ</b>", QueenRole.RoleShowTag);
	}

	[Fact]
	public void CreateAbility_CreatesButtonAndReturnsRoleTag()
	{
		// Arrange
		QueenRole role = createInitializedQueen();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.Equal(QueenRole.RoleShowTag, role.GetRoleTag());
	}

	[Fact]
	public void IsAbilityUse_WhenTargetInRange_ReturnsTrue()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canUse = queen.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_SendsCreateServantReplaceRoleRpc()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		p2Info.SetupGet(d => d.Role).Returns(this.context.LocalRoleBehaviourMock.Object);
		ExtremeRoleManager.GameRole[1] = queen;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		MockSetupHelper.SetupDestroyableSingletonMock<RoleManager>();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		p2.SetupGet(p => p.Data).Returns(p2Info.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		queen.IsAbilityUse();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		bool used = queen.UseAbility();

		// Assert
		Assert.True(used);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ReplaceRole,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal(
			[(byte)1, (byte)2, (byte)ExtremeRoleManager.ReplaceOperation.CreateServant],
			this.context.WrittenBytes);
	}

	[Fact]
	public void TargetToServant_ConvertsCrewRole()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.SetControlId(2);
		ExtremeRoleManager.GameRole[1] = queen;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		Mock<RoleBehaviour> crewRole = new(IntPtr.Zero);
		crewRole.SetupGet(r => r.Role).Returns(RoleTypes.Crewmate);
		p2Info.SetupGet(i => i.Role).Returns(crewRole.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);

		// Act
		QueenRole.TargetToServant(1, 2);

		// Assert
		Assert.IsType<ServantRole>(ExtremeRoleManager.GameRole[2]);
	}

	[Fact]
	public void TargetToServant_ConvertsNeutralRole()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.SetControlId(4);
		ExtremeRoleManager.GameRole[1] = queen;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Neutral", Vector3.zero, false, false);
		Mock<RoleBehaviour> crewRole = new(IntPtr.Zero);
		crewRole.SetupGet(r => r.Role).Returns(RoleTypes.Crewmate);
		p2Info.SetupGet(i => i.Role).Returns(crewRole.Object);
		ExtremeRoleManager.GameRole[2] = new Jester();
		PlayerCache.AddPlayerControl(p2.Object);

		// Act
		QueenRole.TargetToServant(1, 2);

		// Assert
		Assert.IsType<ServantRole>(ExtremeRoleManager.GameRole[2]);
	}

	[Fact]
	public void TargetToServant_ConvertsVanillaRole()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.SetControlId(4);
		ExtremeRoleManager.GameRole[1] = queen;
		var (p3, p3Info) = RoleTestContext.CreatePlayerMock(3, "Vanilla", Vector3.zero, false, false);
		Mock<RoleBehaviour> crewRole = new(IntPtr.Zero);
		crewRole.SetupGet(r => r.Role).Returns(RoleTypes.Crewmate);
		p3Info.SetupGet(i => i.Role).Returns(crewRole.Object);
		ExtremeRoleManager.GameRole[3] = new VanillaRoleWrapper(RoleTypes.Crewmate);
		PlayerCache.AddPlayerControl(p3.Object);

		// Act
		QueenRole.TargetToServant(1, 3);

		// Assert
		Assert.IsType<ServantRole>(ExtremeRoleManager.GameRole[3]);
	}

	[Fact]
	public void TargetToServant_WhenQueenMissing_DoesNotConvertRole()
	{
		// Arrange
		ExtremeRoleManager.GameRole[1] = new SpecialCrew();
		SpecialCrew originalRole = new();
		ExtremeRoleManager.GameRole[2] = originalRole;

		// Act
		QueenRole.TargetToServant(1, 2);

		// Assert
		Assert.Same(originalRole, ExtremeRoleManager.GameRole[2]);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenServantMatchesControlId_ReturnsQueenWhite()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.SetControlId(2);
		queen.AddServantPlayer(2);
		ServantRole servant = new(1, queen, new SpecialCrew());
		servant.SetControlId(2);

		// Act
		Color seeColor = queen.GetTargetRoleSeeColor(servant, 2);

		// Assert
		Assert.Equal(ColorPalette.QueenWhite, seeColor);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenServantDifferentControlId_ReturnsWhite()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.SetControlId(1);
		QueenRole otherQueen = createInitializedQueen();
		otherQueen.SetControlId(99);
		ServantRole otherServant = new(99, otherQueen, new SpecialCrew());
		otherServant.SetControlId(99);

		// Act
		Color otherColor = queen.GetTargetRoleSeeColor(otherServant, 9);

		// Assert
		Assert.Equal(Palette.White, otherColor);
	}

	[Fact]
	public void GetRolePlayerNameTag_WhenServantTracked_ReturnsQueenTag()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);

		// Act
		string tag = queen.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.Contains(QueenRole.RoleShowTag, tag);
	}

	[Fact]
	public void GetRolePlayerNameTag_WhenNotServant_ReturnsEmpty()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();

		// Act
		string tag = queen.GetRolePlayerNameTag(new SpecialCrew(), 9);

		// Assert
		Assert.Equal(string.Empty, tag);
	}

	[Fact]
	public void HookMurderPlayer_WhenServantKillsOther_ReducesQueenKillTimer()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		var (servant, _) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, false, false);

		// Act
		queen.HookMurderPlayer(servant.Object, victim.Object);

		// Assert
		Assert.True(this.context.LocalPlayerMock.Object.killTimer < 20.0f);
	}

	[Fact]
	public void HookMurderPlayer_WhenServantSelfKills_DoesNotChangeKillTimer()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		var (servant, _) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);

		// Act
		queen.HookMurderPlayer(servant.Object, servant.Object);

		// Assert
		Assert.Equal(20.0f, this.context.LocalPlayerMock.Object.killTimer);
	}

	[Fact]
	public void HookMurderPlayer_WhenKillTimerZero_DoesNotChangeKillTimer()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		this.context.LocalPlayerMock.Object.killTimer = 0.0f;
		var (servant, _) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, false, false);

		// Act
		queen.HookMurderPlayer(servant.Object, victim.Object);

		// Assert
		Assert.Equal(0.0f, this.context.LocalPlayerMock.Object.killTimer);
	}

	[Fact]
	public void Update_WhenServantCompletesAllTasks_ReducesKillTimerAndSetsHasOtherKillCool()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		var (servant, servantInfo) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(true);
		servantInfo.SetupGet(i => i.Tasks).Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);
		PlayerCache.AddPlayerControl(servant.Object);

		// Act
		queen.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(this.context.LocalPlayerMock.Object.killTimer < 20.0f);
		Assert.True(queen.HasOtherKillCool);
	}

	[Fact]
	public void Update_WhenNoTasks_DoesNotChangeKillTimer()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		this.context.LocalPlayerInfoMock
			.SetupGet(i => i.Tasks)
			.Returns(RoleTestContext.CreateIl2CppListMock<NetworkedPlayerInfo.TaskInfo>().Object);

		// Act
		queen.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(20.0f, this.context.LocalPlayerMock.Object.killTimer);
	}

	[Fact]
	public void Update_WhenOutsideTaskPhase_DoesNotChangeKillTimer()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		this.context.SetProgressState(GameProgressSystem.Progress.None);

		// Act
		queen.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(20.0f, this.context.LocalPlayerMock.Object.killTimer);
	}

	[Fact]
	public void ExiledAction_ExilesServant()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		var (servant, _) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(servant.Object);
		servant.Setup(p => p.Exiled());

		// Act
		queen.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		servant.Verify(p => p.Exiled(), Times.Once);
	}

	[Fact]
	public void RemoveServantPlayer_RemovesNameTag()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);

		// Act
		queen.RemoveServantPlayer(2);

		// Assert
		string tag = queen.GetRolePlayerNameTag(new SpecialCrew(), 2);
		Assert.Equal(string.Empty, tag);
	}

	[Fact]
	public void RolePlayerKilledAction_MurdersServant()
	{
		// Arrange
		QueenRole self = createInitializedQueen();
		self.SetControlId(1);
		self.AddServantPlayer(2);
		var (servant, _) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(servant.Object);
		servant.Setup(p => p.MurderPlayer(It.IsAny<PlayerControl>(), It.IsAny<MurderResultFlags>()));

		// Act
		self.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		servant.Verify(p => p.MurderPlayer(servant.Object, It.IsAny<MurderResultFlags>()), Times.Once);
	}

	[Fact]
	public void AllReset_MurdersServant()
	{
		// Arrange
		QueenRole self = createInitializedQueen();
		self.SetControlId(1);
		self.AddServantPlayer(2);
		var (servant, _) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(servant.Object);
		servant.Setup(p => p.MurderPlayer(It.IsAny<PlayerControl>(), It.IsAny<MurderResultFlags>()));

		// Act
		self.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		servant.Verify(p => p.MurderPlayer(servant.Object, It.IsAny<MurderResultFlags>()), Times.Once);
	}

	[Fact]
	public void IsSameTeam_WithSameControlId_ReturnsTrue()
	{
		// Arrange
		QueenRole self = createInitializedQueen();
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
		QueenRole self = createInitializedQueen();
		self.SetControlId(1);
		QueenRole other = createInitializedQueen();
		other.SetControlId(2);

		// Act
		bool sameTeam = self.IsSameTeam(other);

		// Assert
		Assert.False(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithOtherRole_ReturnsFalse()
	{
		// Arrange
		QueenRole self = createInitializedQueen();
		self.SetControlId(1);

		// Act
		bool sameTeam = self.IsSameTeam(new SpecialCrew());

		// Assert
		Assert.False(sameTeam);
	}

	[Fact]
	public void KnightStatus_Update_WhenTaskGageMeetsThreshold_SetsSeeQweenTrue()
	{
		// Arrange
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(2, 1, 2, false, false);
		KnightStatus status = new(true, 50, false);

		// Act
		status.Update(player);

		// Assert
		Assert.True(status.SeeQween);
	}

	[Fact]
	public void KnightStatus_Update_WhenHasTaskFalse_KeepsSeeQweenFalse()
	{
		// Arrange
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(2, 2, 2, false, false);
		KnightStatus status = new(false, 50, true);

		// Act
		status.Update(player);

		// Assert
		Assert.False(status.SeeQween);
		Assert.True(status.IsSub);
	}

	[Fact]
	public void PawnStatus_Update_WhenTaskGageMeetsThreshold_SetsSeeQweenTrue()
	{
		// Arrange
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(2, 1, 2, false, false);
		PawnStatus status = new(true, 50);

		// Act
		status.Update(player);

		// Assert
		Assert.True(status.SeeQween);
	}

	[Fact]
	public void PawnStatus_Update_WhenTaskGageBelowThreshold_KeepsSeeQweenFalse()
	{
		// Arrange
		PlayerControl player = RoleTestContext.CreatePlayerWithTasks(2, 1, 4, false, false);
		PawnStatus status = new(true, 50);

		// Act
		status.Update(player);

		// Assert
		Assert.False(status.SeeQween);
	}

	private static QueenRole createInitializedQueen()
	{
		QueenRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
