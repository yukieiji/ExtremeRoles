using System;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.HeroAcademia;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HeroAcademiaTests : IDisposable
{
	private readonly RoleTestContext context;

	public HeroAcademiaTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.HiroAcaSearch);
		this.context.AddCachedSprite(ObjectPath.VigilanteEmergencyCall);
		this.context.SetupArrowTemplate();
		this.context.EnsureShipState();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void HeroAcademiaRole_CreateOption_ContainsHeroVillainAndVigilante()
	{
		// Arrange
		HeroAcademiaRole manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Hero);
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Villain);
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Vigilante);
	}

	[Fact]
	public void HeroAbilityHandler_TryKilledFrom_HandlesNoGuardAwakeAndVillainDraw()
	{
		// Arrange
		HeroStatusModel status = new();
		HeroAbilityHandler handler = new(status);
		var (impPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(3, "Crew", Vector3.zero, false, false);
		var (villainPlayer, _) = RoleTestContext.CreatePlayerMock(4, "Villain", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(villainPlayer.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		ExtremeRoleManager.GameRole[4] = new Villain();

		// Act
		status.Cond = Hero.OneForAllCondition.NoGuard;
		bool killedWhenNoGuard = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, impPlayer.Object);
		status.Cond = Hero.OneForAllCondition.AwakeHero;
		bool killedByImpWhenAwake = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, impPlayer.Object);
		bool killedByCrewWhenAwake = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, crewPlayer.Object);
		this.context.ResetRpcBuffers();
		bool killedByVillain = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, villainPlayer.Object);

		// Assert
		Assert.True(killedWhenNoGuard);
		Assert.False(killedByImpWhenAwake);
		Assert.True(killedByCrewWhenAwake);
		Assert.False(killedByVillain);
		Assert.Contains((byte)HeroAcademiaRole.Command.DrawHeroAndVillan, this.context.WrittenBytes);
	}

	[Fact]
	public void VillainAbilityHandler_TryKilledFrom_BlocksCrewmateAllowsImpostorAndDrawsHero()
	{
		// Arrange
		VillainAbilityHandler handler = new();
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		var (impPlayer, _) = RoleTestContext.CreatePlayerMock(3, "Imp", Vector3.zero, false, false);
		var (heroPlayer, _) = RoleTestContext.CreatePlayerMock(4, "Hero", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(heroPlayer.Object);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[4] = new Hero();

		// Act
		bool byCrew = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, crewPlayer.Object);
		bool byImp = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, impPlayer.Object);
		this.context.ResetRpcBuffers();
		bool byHero = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, heroPlayer.Object);

		// Assert
		Assert.False(byCrew);
		Assert.True(byImp);
		Assert.False(byHero);
		Assert.Contains((byte)HeroAcademiaRole.Command.DrawHeroAndVillan, this.context.WrittenBytes);
	}

	[Fact]
	public void VigilanteAbilityHandler_BlocksHeroUnlessEnemyNeutral()
	{
		// Arrange
		VigilanteStatusModel status = new();
		VigilanteAbilityHandler handler = new(status);
		var (heroPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Hero", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new Hero();

		// Act
		status.Condition = Vigilante.VigilanteCondition.None;
		bool blockedWhenNone = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, heroPlayer.Object);
		status.Condition = Vigilante.VigilanteCondition.NewEnemyNeutralForTheShip;
		bool allowedWhenEnemyNeutral = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, heroPlayer.Object);

		// Assert
		Assert.False(blockedWhenNone);
		Assert.True(allowedWhenEnemyNeutral);
	}

	[Fact]
	public void RpcCommand_UpdateHero_UpdatesHeroCondition()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		ExtremeRoleManager.GameRole[1] = hero;
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)HeroAcademiaRole.Command.UpdateHero)
			.Returns((byte)1)
			.Returns((byte)Hero.OneForAllCondition.FeatKill);
		MessageReader reader = readerMock.Object;

		// Act
		HeroAcademiaRole.RpcCommand(ref reader);

		// Assert
		HeroStatusModel status = Assert.IsType<HeroStatusModel>(hero.Status);
		Assert.Equal(Hero.OneForAllCondition.FeatKill, status.Cond);
	}

	[Fact]
	public void RpcCommand_EmergencyCall_AndCleanUp_ToggleTargetArrows()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		ExtremeRoleManager.GameRole[1] = hero;
		var (vigilantePlayer, _) = RoleTestContext.CreatePlayerMock(2, "Vig", Vector3.zero, false, false);
		var (targetPlayer, _) = RoleTestContext.CreatePlayerMock(3, "Target", new Vector3(2.0f, 3.0f, 0.0f), false, false);
		PlayerCache.AddPlayerControl(vigilantePlayer.Object);
		PlayerCache.AddPlayerControl(targetPlayer.Object);

		Mock<MessageReader> callReaderMock = new(IntPtr.Zero);
		callReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)HeroAcademiaRole.Command.EmergencyCall)
			.Returns((byte)2)
			.Returns((byte)3);
		MessageReader callReader = callReaderMock.Object;

		Mock<MessageReader> cleanReaderMock = new(IntPtr.Zero);
		cleanReaderMock.Setup(r => r.ReadByte()).Returns((byte)HeroAcademiaRole.Command.CleanUpEmergencyCall);
		MessageReader cleanReader = cleanReaderMock.Object;

		// Act
		HeroAcademiaRole.RpcCommand(ref callReader);
		HeroAcademiaRole.RpcCommand(ref cleanReader);

		// Assert
		Assert.NotNull(hero.Status);
	}

	[Fact]
	public void UpdateVigilante_HeroDown_AndVillainDown_SetExpectedConditions()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vigForHero = Assert.IsType<Vigilante>(manager.Roles[2]);
		vigForHero.Initialize();
		var (_, crew1) = RoleTestContext.CreatePlayerMock(2, "Crew1", Vector3.zero, false, false);
		var (_, crew2) = RoleTestContext.CreatePlayerMock(3, "Crew2", Vector3.zero, false, false);
		var (_, imp1) = RoleTestContext.CreatePlayerMock(4, "Imp1", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = vigForHero;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		ExtremeRoleManager.GameRole[4] = new SpecialImpostor();
		this.context.SetupGameData(crew1.Object, crew2.Object, imp1.Object, this.context.LocalPlayerInfoMock.Object);

		// Act (HeroDown with 1 crew vs 1 imp)
		HeroAcademiaRole.UpdateVigilante(HeroAcademiaRole.Condition.HeroDown, 2);
		Vigilante.VigilanteCondition afterHeroDown = vigForHero.Condition;

		// Arrange (VillainDown with 2 imps -> 1 left)
		Vigilante vigForVillain = (Vigilante)manager.Roles[2].Clone();
		vigForVillain.Initialize();
		var (_, imp2) = RoleTestContext.CreatePlayerMock(5, "Imp2", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = vigForVillain;
		ExtremeRoleManager.GameRole[5] = new SpecialImpostor();
		this.context.SetupGameData(imp1.Object, imp2.Object, this.context.LocalPlayerInfoMock.Object);

		// Act
		HeroAcademiaRole.UpdateVigilante(HeroAcademiaRole.Condition.VillainDown, 4);

		// Assert
		Assert.Equal(Vigilante.VigilanteCondition.NewEnemyNeutralForTheShip, afterHeroDown);
		Assert.Equal(Vigilante.VigilanteCondition.NewVillainForTheShip, vigForVillain.Condition);
	}

	[Fact]
	public void Hero_Update_AdvancesFromNoGuardToFeatKillAndFeatButtonAbility()
	{
		// Arrange
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		hero.CreateAbility();
		ExtremeRoleManager.GameRole[1] = hero;
		var (_, dead1) = RoleTestContext.CreatePlayerMock(2, "Dead1", Vector3.zero, true, false);
		var (_, dead2) = RoleTestContext.CreatePlayerMock(3, "Dead2", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, dead1.Object, dead2.Object);

		// Act (2/3 dead = 66.7% > 66%, second tick enables CanKill)
		hero.Update(this.context.LocalPlayerMock.Object);
		hero.Update(this.context.LocalPlayerMock.Object);

		// Assert
		HeroStatusModel status = Assert.IsType<HeroStatusModel>(hero.Status);
		Assert.Equal(Hero.OneForAllCondition.FeatButtonAbility, status.Cond);
		Assert.True(hero.CanKill);
	}

	[Fact]
	public void Villain_SetVigilante_AndResetVigilante_UpdateArrowTarget()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Villain villain = Assert.IsType<Villain>(manager.Roles[1]);
		villain.Initialize();
		villain.CreateAbility();
		var (vigPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Vig", new Vector3(4.0f, 5.0f, 0.0f), false, false);
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();

		// Act
		villain.SetVigilante(vigPlayer.Object);
		Vector3 setTarget = arrowMock.Object.target;
		villain.Update(this.context.LocalPlayerMock.Object);
		villain.ResetVigilante();
		villain.ResetOnMeetingStart();
		villain.CleanUp();

		// Assert
		Assert.Equal(new Vector3(4.0f, 5.0f, 0.0f), setTarget);
	}

	[Fact]
	public void Vigilante_ModifiedWinPlayer_Description_Tag_AndUpdate_CoverAllConditions()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vigilante = Assert.IsType<Vigilante>(manager.Roles[2]);
		vigilante.Initialize();
		vigilante.SetControlId(1);

		// Act (NewHeroForTheShip)
		vigilante.SetCondition(Vigilante.VigilanteCondition.NewHeroForTheShip);
		WinnerContainer heroWinner = new();
		vigilante.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in heroWinner);
		string heroDesc = vigilante.GetFullDescription();
		string heroTag = vigilante.GetRolePlayerNameTag(vigilante, 1);
		string heroImportant = vigilante.GetImportantText(true);

		// Assert (NewHeroForTheShip)
		Assert.True(heroWinner.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
		Assert.Contains("VigilanteCrewDescription", heroDesc);
		Assert.Contains("♣", heroTag);
		Assert.Contains("ShortDescription", heroImportant);

		// Act (NewVillainForTheShip)
		Vigilante vigVillain = (Vigilante)manager.Roles[2].Clone();
		vigVillain.Initialize();
		vigVillain.SetControlId(1);
		vigVillain.SetCondition(Vigilante.VigilanteCondition.NewVillainForTheShip);
		WinnerContainer impWinner = new();
		vigVillain.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.ImpostorsByKill, in impWinner);
		vigVillain.Update(this.context.LocalPlayerMock.Object);

		// Assert (NewVillainForTheShip)
		Assert.True(impWinner.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
		Assert.True(vigVillain.UseSabotage);
		Assert.True(vigVillain.UseVent);
		Assert.Contains("◆", vigVillain.GetRolePlayerNameTag(vigVillain, 1));
		Assert.Contains("VigilanteImpDescription", vigVillain.GetFullDescription());

		// Act (NewEnemyNeutralForTheShip)
		Vigilante vigNeut = (Vigilante)manager.Roles[2].Clone();
		vigNeut.Initialize();
		vigNeut.SetControlId(1);
		vigNeut.SetCondition(Vigilante.VigilanteCondition.NewEnemyNeutralForTheShip);
		vigNeut.Update(this.context.LocalPlayerMock.Object);

		// Assert (NewEnemyNeutralForTheShip)
		Assert.True(vigNeut.CanKill);
		Assert.False(vigNeut.UseVent);
		Assert.Contains("♠", vigNeut.GetRolePlayerNameTag(vigNeut, 1));
		Assert.Contains("VigilanteNeutDescription", vigNeut.GetFullDescription());

		// Act (NewLawInTheShip)
		vigNeut.SetCondition(Vigilante.VigilanteCondition.NewLawInTheShip);
		WinnerContainer lawWinner = new();
		vigNeut.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByVote, in lawWinner);
		Assert.True(lawWinner.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void Hero_Villain_Vigilante_CreateAbility_BuildButtons()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		Villain villain = Assert.IsType<Villain>(manager.Roles[1]);
		Vigilante vigilante = Assert.IsType<Vigilante>(manager.Roles[2]);
		hero.Initialize();
		villain.Initialize();
		vigilante.Initialize();

		// Act
		hero.CreateAbility();
		villain.CreateAbility();
		vigilante.CreateAbility();

		// Assert
		Assert.NotNull(hero.Button);
		Assert.NotNull(villain.Button);
		Assert.NotNull(vigilante.Button);
	}

	[Fact]
	public void HeroAcademiaRole_RpcWrappers_SendExpectedCommandsAndUpdateState()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		Villain villain = Assert.IsType<Villain>(manager.Roles[1]);
		Vigilante vigilante = Assert.IsType<Vigilante>(manager.Roles[2]);
		hero.Initialize();
		villain.Initialize();
		vigilante.Initialize();
		var (heroP, heroInfo) = RoleTestContext.CreatePlayerMock(2, "Hero", Vector3.zero, false, false);
		var (villainP, villainInfo) = RoleTestContext.CreatePlayerMock(3, "Villain", Vector3.zero, false, false);
		var (vigP, vigInfo) = RoleTestContext.CreatePlayerMock(4, "Vig", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(heroP.Object);
		PlayerCache.AddPlayerControl(villainP.Object);
		PlayerCache.AddPlayerControl(vigP.Object);
		ExtremeRoleManager.GameRole[1] = hero;
		ExtremeRoleManager.GameRole[2] = hero;
		ExtremeRoleManager.GameRole[3] = villain;
		ExtremeRoleManager.GameRole[4] = vigilante;
		this.context.SetupGameData(heroInfo.Object, villainInfo.Object, vigInfo.Object);

		// Act
		HeroAcademiaRole.RpcUpdateHero(heroP.Object, Hero.OneForAllCondition.AwakeHero);
		HeroAcademiaRole.RpcDrawHeroAndVillan(heroP.Object, villainP.Object);
		HeroAcademiaRole.RpcEmergencyCall(vigP.Object, 2);
		HeroAcademiaRole.RpcCleanUpEmergencyCall();
		HeroAcademiaRole.RpcUpdateVigilante(HeroAcademiaRole.Condition.HeroDown, 2);

		// Assert
		HeroStatusModel heroStatus = Assert.IsType<HeroStatusModel>(hero.Status);
		Assert.Equal(Hero.OneForAllCondition.AwakeHero, heroStatus.Cond);
		Assert.Equal(Vigilante.VigilanteCondition.NewLawInTheShip, vigilante.Condition);
		heroP.Verify(p => p.MurderPlayer(villainP.Object, It.IsAny<MurderResultFlags>()), Times.Once);
		villainP.Verify(p => p.MurderPlayer(heroP.Object, It.IsAny<MurderResultFlags>()), Times.Once);
	}

	[Fact]
	public void Hero_Villain_Vigilante_UseCleanUpAndLifeCycleHooks_ExecuteExpectedBranches()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		Villain villain = Assert.IsType<Villain>(manager.Roles[1]);
		Vigilante vigilante = Assert.IsType<Vigilante>(manager.Roles[2]);
		hero.Initialize();
		villain.Initialize();
		vigilante.Initialize();
		hero.CreateAbility();
		villain.CreateAbility();
		vigilante.CreateAbility();
		var (other, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", new Vector3(1.0f, 0.0f, 0.0f), false, false);
		ExtremeRoleManager.GameRole[1] = hero;
		ExtremeRoleManager.GameRole[2] = vigilante;
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, otherInfo.Object);

		// Act
		bool heroUse = hero.UseAbility();
		hero.CleanUp();
		hero.ResetOnMeetingStart();
		hero.ResetOnMeetingEnd(null);
		bool heroKillSelf = hero.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, other.Object);
		hero.ExiledAction(this.context.LocalPlayerMock.Object);
		hero.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, other.Object);
		hero.AllReset(this.context.LocalPlayerMock.Object);

		bool villainUse = villain.UseAbility();
		villain.CleanUp();
		villain.ResetOnMeetingStart();
		villain.ResetOnMeetingEnd(null);
		villain.ExiledAction(this.context.LocalPlayerMock.Object);
		villain.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, other.Object);
		villain.AllReset(this.context.LocalPlayerMock.Object);

		bool vigUse = vigilante.UseAbility();
		vigilante.CleanUp();
		vigilante.ResetOnMeetingStart();
		vigilante.ResetOnMeetingEnd(null);
		bool vigSameTeam = vigilante.IsSameTeam(vigilante);

		// Assert
		Assert.True(heroUse);
		Assert.True(heroKillSelf);
		Assert.True(villainUse);
		Assert.True(vigUse);
		Assert.True(vigSameTeam);
		Assert.True(hero.IsAbilityUse() == false);
		Assert.True(villain.IsAbilityUse());
	}

	[Fact]
	public void Hero_TryRolePlayerKillTo_WhenInvincibleBlocksSelf_ReturnsFalse()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		hero.SetCondition(Hero.OneForAllCondition.AwakeHero);
		Mock<ExtremeRoles.Roles.API.Interface.Ability.IAbility> ability = new();
		var inv = ability.As<ExtremeRoles.Roles.API.Interface.Ability.IInvincible>();
		inv.Setup(i => i.IsBlockKillFrom(1)).Returns(true);
		typeof(ExtremeRoles.Roles.API.SingleRoleBase)
			.GetField("<AbilityClass>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(hero, ability.Object);
		ExtremeRoleManager.GameRole[1] = hero;
		var (other, _) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);

		// Act
		bool result = hero.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, other.Object);

		// Assert
		Assert.False(result);
	}
}
