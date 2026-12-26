using System;

using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LoverTests : IDisposable
{
	private readonly RoleTestContext context;

	public LoverTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void RoleSpecificInit_WhenIsNeutralTrueAndBecomeNeutralFalse_ConvertsTeamToNeutral()
	{
		// Arrange
		Lover role = createInitializedLover(true, false, 1);

		// Act
		ExtremeRoleType team = role.Core.Team;

		// Assert
		Assert.Equal(ExtremeRoleType.Neutral, team);
	}

	[Fact]
	public void RoleSpecificInit_WhenBecomeNeutralTrue_KeepsInitialTeamUntilTriggered()
	{
		// Arrange
		Lover role = createInitializedLover(true, true, 1);

		// Act
		ExtremeRoleType team = role.Core.Team;

		// Assert
		Assert.Equal(ExtremeRoleType.Crewmate, team);
	}

	[Fact]
	public void TeamTagAndColor_MatchOnlySameControlIdLover()
	{
		// Arrange
		Lover self = createInitializedLover(false, false, 1);
		self.SetControlId(3);
		Lover partner = createInitializedLover(false, false, 2);
		partner.SetControlId(3);
		Lover otherGroup = createInitializedLover(false, false, 4);
		otherGroup.SetControlId(4);
		SpecialCrew crew = new();

		// Act
		bool samePartner = self.IsSameTeam(partner);
		bool sameOther = self.IsSameTeam(otherGroup);
		Color partnerColor = self.GetTargetRoleSeeColor(partner, 2);
		string partnerTag = self.GetRolePlayerNameTag(partner, 2);
		string crewTag = self.GetRolePlayerNameTag(crew, 3);

		// Assert
		Assert.True(samePartner);
		Assert.False(sameOther);
		Assert.Equal(ColorPalette.LoverPink, partnerColor);
		Assert.Contains("♥", partnerTag);
		Assert.Equal(string.Empty, crewTag);
	}

	[Fact]
	public void ChangeAllLoverToNeutral_UpdatesOnlySameControlIdLovers()
	{
		// Arrange
		Lover self = createInitializedLover(false, false, 1);
		self.SetControlId(7);
		Lover partner = createInitializedLover(false, false, 2);
		partner.SetControlId(7);
		Lover otherGroup = createInitializedLover(false, false, 3);
		otherGroup.SetControlId(8);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Partner", Vector3.zero, false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "Other", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object, p3.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		ExtremeRoleManager.GameRole[3] = otherGroup;

		// Act
		self.ChangeAllLoverToNeutral();

		// Assert
		Assert.Equal(ExtremeRoleType.Neutral, self.Core.Team);
		Assert.False(self.HasTask);
		Assert.Equal(ExtremeRoleType.Neutral, partner.Core.Team);
		Assert.False(partner.HasTask);
		Assert.Equal(ExtremeRoleType.Crewmate, otherGroup.Core.Team);
	}

	[Fact]
	public void GetFullDescription_ListsSameControlIdLoverNames()
	{
		// Arrange
		Lover self = createInitializedLover(false, false, 1);
		self.SetControlId(7);
		Lover partner = createInitializedLover(false, false, 2);
		partner.SetControlId(7);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Sweetheart", Vector3.zero, false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "Stranger", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object, p3.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		ExtremeRoleManager.GameRole[3] = new SpecialImpostor();

		// Act
		string desc = self.GetFullDescription();

		// Assert
		Assert.Contains("LocalPlayer", desc);
		Assert.Contains("Sweetheart", desc);
		Assert.DoesNotContain("Stranger", desc);
	}

	[Fact]
	public void RoleSpecificInit_WithBecomeNeutralKillerOptions_StoresKillerSettings()
	{
		// Arrange
		LoverManager manager = new();
		manager.CreateRoleAllOption();
		Lover role = Assert.IsType<Lover>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.IsNeutral, 1);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomNeutral, 1);
		this.context.SetOptionSelection(manager.Loader, KillerCommonOption.HasOtherKillCool, 1);
		this.context.SetOptionSelection(manager.Loader, KillerCommonOption.HasOtherKillRange, 1);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomeNeutralLoverHasOtherVision, 1);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomeNeutralLoverCanUseVent, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.HasOtherKillCool);
		Assert.True(role.HasOtherKillRange);
	}

	[Fact]
	public void GetFullDescription_WhenNeutralKiller_ReturnsKillerDescription()
	{
		// Arrange
		Lover neutralKiller = createInitializedLover(true, true, 1);
		neutralKiller.CanKill = true;
		neutralKiller.CanHasAnotherRole = false;
		neutralKiller.Core.Team = ExtremeRoleType.Neutral;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);

		// Act
		string desc = neutralKiller.GetFullDescription();

		// Assert
		Assert.Contains("LoverNeutralKillerFullDescription", desc);
	}

	[Fact]
	public void GetFullDescription_WhenImpostorLover_ReturnsImpostorDescription()
	{
		// Arrange
		Lover impostorLover = createInitializedLover(false, false, 2);
		impostorLover.Core.Team = ExtremeRoleType.Impostor;
		impostorLover.CanHasAnotherRole = false;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);

		// Act
		string desc = impostorLover.GetFullDescription();

		// Assert
		Assert.Contains("LoverImposterFullDescription", desc);
	}

	[Fact]
	public void GetFullDescription_WhenNeutralNonKiller_ReturnsNeutralDescription()
	{
		// Arrange
		Lover neutralLover = createInitializedLover(true, false, 3);
		neutralLover.CanHasAnotherRole = false;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);

		// Act
		string desc = neutralLover.GetFullDescription();

		// Assert
		Assert.Contains("LoverNeutralFullDescription", desc);
	}

	[Fact]
	public void GetImportantText_WhenNeutralKillerWithoutAnotherRole_ReturnsKillerShortDescription()
	{
		// Arrange
		Lover neutralKiller = createInitializedLover(true, true, 1);
		neutralKiller.CanKill = true;
		neutralKiller.CanHasAnotherRole = false;
		neutralKiller.Core.Team = ExtremeRoleType.Neutral;

		// Act
		string text = neutralKiller.GetImportantText(true);

		// Assert
		Assert.Contains("LoverKillerShortDescription", text);
	}

	[Fact]
	public void GetImportantText_WhenNeutralKillerWithAnotherRole_IncludesAnotherRoleInfo()
	{
		// Arrange
		Lover neutralKiller = createInitializedLover(true, true, 1);
		neutralKiller.CanKill = true;
		neutralKiller.CanHasAnotherRole = false;
		neutralKiller.Core.Team = ExtremeRoleType.Neutral;
		neutralKiller.AnotherRole = new SpecialCrew();

		// Act
		string text = neutralKiller.GetImportantText(false);

		// Assert
		Assert.Contains("SpecialCrew", text);
	}

	[Fact]
	public void GetIntroDescription_FormatsAliveLoverPartnerNames()
	{
		// Arrange
		Lover self = createInitializedLover(false, false, 1);
		self.SetControlId(9);
		Lover p2Role = createInitializedLover(false, false, 9);
		Lover p3Role = createInitializedLover(false, false, 9);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Romeo", Vector3.zero, false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "Juliet", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object, p3.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		PlayerCache.AddPlayerControl(p3.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = p2Role;
		ExtremeRoleManager.GameRole[3] = p3Role;

		// Act
		string intro = self.GetIntroDescription();

		// Assert
		Assert.Contains("Romeo", intro);
		Assert.Contains("Juliet", intro);
		Assert.Contains("andFirst", intro);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenBecomeNeutralFalse_MurdersPartner()
	{
		// Arrange
		this.context.EnsureShipState();
		Lover self = createInitializedLover(false, false, 5);
		Lover partner = createInitializedLover(false, false, 5);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Partner", Vector3.zero, false, false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		this.context.LocalPlayerInfoMock.SetupGet(i => i.IsDead).Returns(true);

		// Act
		self.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		p2.Verify(p => p.MurderPlayer(p2.Object, Moq.It.IsAny<MurderResultFlags>()), Moq.Times.Once);
	}

	[Fact]
	public void ExiledAction_WhenBecomeNeutralFalse_ExilesPartner()
	{
		// Arrange
		this.context.EnsureShipState();
		Lover self = createInitializedLover(false, false, 5);
		Lover partner = createInitializedLover(false, false, 5);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Partner", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		this.context.LocalPlayerInfoMock.SetupGet(i => i.IsDead).Returns(true);

		// Act
		self.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		p2.Verify(p => p.Exiled(), Moq.Times.Once);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenBecomeNeutralTrue_PromotesPartnerToNeutralKiller()
	{
		// Arrange
		this.context.EnsureShipState();
		Lover self = createInitializedBecomeNeutralLover(5, hasOtherVision: true, visionSelection: 11, applyEnv: true, canUseVent: true);
		Lover partner = createInitializedBecomeNeutralLover(5, hasOtherVision: true, visionSelection: 11, applyEnv: true, canUseVent: true);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Partner", Vector3.zero, false, false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		this.context.LocalPlayerInfoMock.SetupGet(i => i.IsDead).Returns(true);

		// Act
		self.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Lover promoted = Assert.IsType<Lover>(ExtremeRoleManager.GameRole[2]);
		Assert.Equal(ExtremeRoleType.Neutral, promoted.Core.Team);
		Assert.True(promoted.CanKill);
		Assert.False(promoted.HasTask);
		Assert.True(promoted.HasOtherVision);
		Assert.Equal(3.0f, promoted.Vision, 3);
		Assert.True(promoted.IsApplyEnvironmentVision);
		Assert.True(promoted.UseVent);
		p2.Verify(p => p.MurderPlayer(Moq.It.IsAny<PlayerControl>(), Moq.It.IsAny<MurderResultFlags>()), Moq.Times.Never);
	}

	[Fact]
	public void ExiledAction_WhenBecomeNeutralTrue_PromotesPartnerToNeutralKiller()
	{
		// Arrange
		this.context.EnsureShipState();
		Lover self = createInitializedBecomeNeutralLover(5, hasOtherVision: false, visionSelection: 0, applyEnv: false, canUseVent: false);
		Lover partner = createInitializedBecomeNeutralLover(5, hasOtherVision: false, visionSelection: 0, applyEnv: false, canUseVent: false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Partner", Vector3.zero, false, false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoleManager.GameRole[1] = self;
		ExtremeRoleManager.GameRole[2] = partner;
		this.context.LocalPlayerInfoMock.SetupGet(i => i.IsDead).Returns(true);

		// Act
		self.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Lover promoted = Assert.IsType<Lover>(ExtremeRoleManager.GameRole[2]);
		Assert.Equal(ExtremeRoleType.Neutral, promoted.Core.Team);
		Assert.True(promoted.CanKill);
		Assert.False(promoted.HasTask);
		p2.Verify(p => p.Exiled(), Moq.Times.Never);
	}

	private Lover createInitializedLover(bool isNeutral, bool becomeNeutral, int controlId)
	{
		LoverManager manager = new();
		manager.CreateRoleAllOption();
		Lover role = Assert.IsType<Lover>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.IsNeutral, isNeutral ? 1 : 0);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomNeutral, becomeNeutral ? 1 : 0);
		role.SetControlId(controlId);
		role.Initialize();
		return role;
	}

	private Lover createInitializedBecomeNeutralLover(
		int controlId,
		bool hasOtherVision,
		int visionSelection,
		bool applyEnv,
		bool canUseVent)
	{
		LoverManager manager = new();
		manager.CreateRoleAllOption();
		Lover role = Assert.IsType<Lover>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.IsNeutral, 1);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomNeutral, 1);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomeNeutralLoverHasOtherVision, hasOtherVision ? 1 : 0);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomeNeutralLoverVision, visionSelection);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomeNeutralLoverApplyEnvironmentVisionEffect, applyEnv ? 1 : 0);
		this.context.SetOptionSelection(manager.Loader, Lover.LoverOption.BecomeNeutralLoverCanUseVent, canUseVent ? 1 : 0);
		role.SetControlId(controlId);
		role.Initialize();
		return role;
	}
}
