using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral.Jackal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class JackalTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockDestroyableSingletonget_InstanceHelper<RoleManager>? previousRoleManagerHelper;
	private readonly MockGameManagerget_InstanceHelper? previousGameManagerHelper;

	public JackalTests()
	{
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		this.previousGameManagerHelper = MockGameManagerget_InstanceHelper.Instance;
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedSprite(ObjectPath.JackalSidekick);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Mock<RoleManager> roleMgr = new(IntPtr.Zero);
		Mock<MockDestroyableSingletonget_InstanceHelper<RoleManager>> roleMgrHelper = new();
		roleMgrHelper.Setup(h => h.Invoke()).Returns(roleMgr.Object);
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = roleMgrHelper.Object;

		Mock<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>> killDist = new(IntPtr.Zero);
		killDist.SetupGet(a => a[0]).Returns(1.0f);
		killDist.SetupGet(a => a[1]).Returns(1.8f);
		killDist.SetupGet(a => a[2]).Returns(2.5f);
		Mock<AmongUs.GameOptions.IGameOptions> opts = new(IntPtr.Zero);
		opts.Setup(o => o.GetFloatArray(AmongUs.GameOptions.FloatArrayOptionNames.KillDistances))
			.Returns(killDist.Object);
		Mock<LogicOptions> logicOpts = new(IntPtr.Zero);
		logicOpts.SetupGet(l => l.currentGameOptions).Returns(opts.Object);
		Mock<GameManager> gm = new(IntPtr.Zero);
		gm.SetupGet(g => g.LogicOptions).Returns(logicOpts.Object);
		Mock<MockGameManagerget_InstanceHelper> gmHelper = new();
		gmHelper.Setup(h => h.Invoke()).Returns(gm.Object);
		MockGameManagerget_InstanceHelper.Instance = gmHelper.Object;
	}

	public void Dispose()
	{
		MockGameManagerget_InstanceHelper.Instance = this.previousGameManagerHelper!;
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureJackalAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Jackal);
		JackalRole role = createInitializedJackal();

		// Act
		role.CreateAbility();
		SingleRoleBase cloned = role.Clone();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
		Assert.IsType<JackalRole>(cloned);
	}

	[Fact]
	public void TargetToSideKick_ReplacesCrewWithSidekick_AndUpdatesSeeColorAndDesc()
	{
		// Arrange
		JackalRole jackal = createInitializedJackal();
		jackal.SetControlId(3);
		ExtremeRoleManager.GameRole[1] = jackal;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Buddy", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		JackalRole.TargetToSideKick(1, 2);
		SingleRoleBase newRole = ExtremeRoleManager.GameRole[2];
		Color seeColor = jackal.GetTargetRoleSeeColor(newRole, 2);
		string desc = jackal.GetFullDescription();
		bool sameTeam = jackal.IsSameTeam(newRole);

		// Assert
		Assert.IsType<SidekickRole>(newRole);
		Assert.Contains((byte)2, jackal.SidekickPlayerId);
		Assert.Equal(ColorPalette.JackalBlue, seeColor);
		Assert.Contains("Buddy", desc);
		Assert.True(sameTeam);
	}

	[Fact]
	public void IsAbilityUse_AndAllReset_AndRolePlayerKilledAction_WorkAsExpected()
	{
		// Arrange
		JackalRole jackal = createInitializedJackal();
		jackal.SetControlId(5);
		ExtremeRoleManager.GameRole[1] = jackal;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Buddy", new Vector3(0.2f, 0f, 0f), false, false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canUse = jackal.IsAbilityUse();
		JackalRole.TargetToSideKick(1, 2);
		jackal.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		bool upgraded = ExtremeRoleManager.GameRole[2] is JackalRole;
		jackal.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(canUse);
		Assert.True(upgraded);
		Assert.Empty(jackal.SidekickPlayerId);
	}

	[Fact]
	public void SidekickToJackal_UpgradesAliveSidekickOnExileOrKill()
	{
		// Arrange
		JackalRole jackal = createInitializedJackal();
		jackal.SetControlId(4);
		ExtremeRoleManager.GameRole[1] = jackal;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Buddy", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		JackalRole.TargetToSideKick(1, 2);

		// Act
		jackal.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.IsType<JackalRole>(ExtremeRoleManager.GameRole[2]);
		Assert.Empty(jackal.SidekickPlayerId);
	}

	[Fact]
	public void UseAbility_BlocksImpostorWhenDisabled_AndReplacesCrewWhenValid()
	{
		// Arrange
		JackalRole jackal = createInitializedJackal();
		var (imp, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (crew, _) = RoleTestContext.CreatePlayerMock(3, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		this.context.ResetRpcBuffers();

		// Act
		bool noTarget = jackal.UseAbility();
		jackal.Target = imp.Object;
		bool impBlocked = jackal.UseAbility();
		jackal.Target = crew.Object;
		bool crewUsed = jackal.UseAbility();
		jackal.ResetOnMeetingStart();
		jackal.ResetOnMeetingEnd(null);

		// Assert
		Assert.False(noTarget);
		Assert.False(impBlocked);
		Assert.True(crewUsed);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void IsSameTeam_AndDerivedStatuses_ReturnExpectedValues()
	{
		// Arrange
		JackalRole self = createInitializedJackal();
		self.SetControlId(1);
		JackalRole other = createInitializedJackal();
		other.SetControlId(2);

		// Act
		SidekickStatus sidekickStatus = new(1, self, false);
		ShepherdStatus shepherdStatus = new(true, 100, false);
		FurryStatus furryStatus = new(true, 100);

		// Assert
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
		Assert.False(self.IsSameTeam(new SpecialCrew()));
		Assert.Equal((byte)1, sidekickStatus.Parent);
		Assert.NotNull(shepherdStatus);
		Assert.NotNull(furryStatus);
	}

	private static JackalRole createInitializedJackal()
	{
		JackalRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
