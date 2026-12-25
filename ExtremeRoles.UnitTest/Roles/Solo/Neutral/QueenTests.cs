using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral.Queen;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class QueenTests : IDisposable
{
	private readonly RoleTestContext context;

	public QueenTests()
	{
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedSprite(ObjectPath.QueenCharm);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureQueenAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Queen);
		QueenRole role = createInitializedQueen();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal("<b>Ⓠ</b>", QueenRole.RoleShowTag);
		Assert.Equal(QueenRole.RoleShowTag, role.GetRoleTag());
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_SelectTargetAndSendRpc()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool canUse = queen.IsAbilityUse();
		bool used = queen.UseAbility();

		// Assert
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void TargetToServant_ConvertsCrewAndUpdatesTagsAndSeeColor()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.SetControlId(2);
		ExtremeRoleManager.GameRole[1] = queen;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		Mock<RoleBehaviour> crewRole = new(IntPtr.Zero);
		crewRole.SetupGet(r => r.Role).Returns(AmongUs.GameOptions.RoleTypes.Crewmate);
		p2Info.SetupGet(i => i.Role).Returns(crewRole.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		Mock<RoleManager> roleMgr = new(IntPtr.Zero);
		Mock<MockDestroyableSingletonget_InstanceHelper<RoleManager>> roleMgrHelper = new();
		roleMgrHelper.Setup(h => h.Invoke()).Returns(roleMgr.Object);
		var prevRoleMgr = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = roleMgrHelper.Object;
		try
		{
			// Act
			QueenRole.TargetToServant(1, 2);
			SingleRoleBase newRole = ExtremeRoleManager.GameRole[2];
			Color seeColor = queen.GetTargetRoleSeeColor(newRole, 2);
			string tag = queen.GetRolePlayerNameTag(newRole, 2);
			bool sameTeam = queen.IsSameTeam(newRole);

			// Assert
			Assert.IsType<ServantRole>(newRole);
			Assert.Equal(ColorPalette.QueenWhite, seeColor);
			Assert.Contains(QueenRole.RoleShowTag, tag);
			Assert.True(sameTeam);
		}
		finally
		{
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = prevRoleMgr!;
		}
	}

	[Fact]
	public void HookMurderPlayer_AndUpdate_ReduceQueenKillCool()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		var (servant, servantInfo) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(true);
		servantInfo.SetupGet(i => i.Tasks).Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(servant.Object);

		// Act - servant kill reduces queen killTimer
		queen.HookMurderPlayer(servant.Object, victim.Object);
		float afterKill = this.context.LocalPlayerMock.Object.killTimer;

		// Act - servant completes all tasks reduces queen killTimer & KillCoolTime
		queen.Update(this.context.LocalPlayerMock.Object);
		float afterTask = this.context.LocalPlayerMock.Object.killTimer;

		// Assert
		Assert.True(afterKill < 20.0f);
		Assert.True(afterTask < afterKill);
		Assert.True(queen.HasOtherKillCool);
	}

	[Fact]
	public void ExiledAction_AndDerivedStatuses_BehaveCorrectly()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.AddServantPlayer(2);
		var (servant, _) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(servant.Object);
		servant.Setup(p => p.Exiled());

		// Act
		queen.ExiledAction(this.context.LocalPlayerMock.Object);
		queen.RemoveServantPlayer(2);
		queen.ResetOnMeetingStart();
		queen.ResetOnMeetingEnd(null);
		ServantStatus servantStatus = new(1, queen, new SpecialCrew());
		KnightStatus knightStatus = new(true, 100, false);
		PawnStatus pawnStatus = new(true, 100);

		// Assert
		servant.Verify(p => p.Exiled(), Times.Once);
		Assert.Equal((byte)1, servantStatus.Parent);
		Assert.NotNull(knightStatus);
		Assert.NotNull(pawnStatus);
	}

	[Fact]
	public void RolePlayerKilledAction_AllReset_AndIsSameTeam_WorkCorrectly()
	{
		// Arrange
		QueenRole self = createInitializedQueen();
		self.SetControlId(1);
		QueenRole other = createInitializedQueen();
		other.SetControlId(2);
		self.AddServantPlayer(2);
		var (servant, _) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(servant.Object);
		servant.Setup(p => p.MurderPlayer(It.IsAny<PlayerControl>(), It.IsAny<MurderResultFlags>()));

		// Act
		self.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		self.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		servant.Verify(p => p.MurderPlayer(servant.Object, It.IsAny<MurderResultFlags>()), Times.Exactly(2));
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
		Assert.False(self.IsSameTeam(new SpecialCrew()));
	}

	[Fact]
	public void TargetToServant_ConvertsNeutralAndVanillaRoles()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		queen.SetControlId(4);
		ExtremeRoleManager.GameRole[1] = queen;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Neutral", Vector3.zero, false, false);
		var (p3, p3Info) = RoleTestContext.CreatePlayerMock(3, "Vanilla", Vector3.zero, false, false);
		Mock<RoleBehaviour> crewRole = new(IntPtr.Zero);
		crewRole.SetupGet(r => r.Role).Returns(AmongUs.GameOptions.RoleTypes.Crewmate);
		p2Info.SetupGet(i => i.Role).Returns(crewRole.Object);
		p3Info.SetupGet(i => i.Role).Returns(crewRole.Object);
		ExtremeRoleManager.GameRole[2] = new ExtremeRoles.Roles.Solo.Neutral.Jester();
		ExtremeRoleManager.GameRole[3] = new ExtremeRoles.Roles.Solo.VanillaRoleWrapper(AmongUs.GameOptions.RoleTypes.Crewmate);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p3.Object);
		Mock<RoleManager> roleMgr = new(IntPtr.Zero);
		Mock<MockDestroyableSingletonget_InstanceHelper<RoleManager>> roleMgrHelper = new();
		roleMgrHelper.Setup(h => h.Invoke()).Returns(roleMgr.Object);
		var prevRoleMgr = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = roleMgrHelper.Object;
		try
		{
			// Act
			QueenRole.TargetToServant(1, 2);
			QueenRole.TargetToServant(1, 3);

				// Assert
			Assert.IsType<ServantRole>(ExtremeRoleManager.GameRole[2]);
			Assert.IsType<ServantRole>(ExtremeRoleManager.GameRole[3]);
		}
		finally
		{
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = prevRoleMgr!;
		}
	}

	[Fact]
	public void TargetToServant_WhenQueenMissing_ReturnsEarly_AndBranchesCoverTaskAndKillEdgeCases()
	{
		// Arrange
		QueenRole queen = createInitializedQueen();
		ExtremeRoleManager.GameRole[1] = new SpecialCrew();
		queen.AddServantPlayer(2);
		var (servant, servantInfo) = RoleTestContext.CreatePlayerMock(2, "Servant", Vector3.zero, false, false);
		var (victim, _) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(servant.Object);
		this.context.LocalPlayerMock.Object.killTimer = 0.0f;

		// Act - missing queen
		QueenRole.TargetToServant(1, 2);

		// Act - kill with self target & zero killTimer does not change
		queen.HookMurderPlayer(servant.Object, servant.Object);
		queen.HookMurderPlayer(servant.Object, victim.Object);

		// Act - update with no tasks / non-task phase returns early
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks)
			.Returns(RoleTestContext.CreateIl2CppListMock<NetworkedPlayerInfo.TaskInfo>().Object);
		queen.Update(this.context.LocalPlayerMock.Object);
		this.context.SetProgressState(GameProgressSystem.Progress.None);
		queen.Update(this.context.LocalPlayerMock.Object);

		// Act - IsSameTeam & GetTargetRoleSeeColor with different controlId
		QueenRole otherQueen = createInitializedQueen();
		otherQueen.SetControlId(99);
		ServantRole otherServant = new(99, otherQueen, new SpecialCrew());
		otherServant.SetControlId(99);
		Color otherColor = queen.GetTargetRoleSeeColor(otherServant, 9);
		string otherTag = queen.GetRolePlayerNameTag(otherServant, 9);

		// Assert
		Assert.Equal(0.0f, this.context.LocalPlayerMock.Object.killTimer);
		Assert.Equal(Palette.White, otherColor);
		Assert.Equal(string.Empty, otherTag);
		Assert.False(queen.IsSameTeam(otherServant));
	}

	private static QueenRole createInitializedQueen()
	{
		QueenRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
