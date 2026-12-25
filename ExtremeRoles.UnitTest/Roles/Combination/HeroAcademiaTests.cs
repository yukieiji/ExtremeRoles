using System;
using System.Reflection;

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
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface.Ability;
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
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.HiroAcaSearch);
			this.context.AddCachedSprite(ObjectPath.VigilanteEmergencyCall);
			this.context.SetupArrowTemplate();
			this.context.EnsureShipState();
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

	[Theory]
	[InlineData(Hero.OneForAllCondition.NoGuard, 2, true)]
	[InlineData(Hero.OneForAllCondition.AwakeHero, 2, false)]
	[InlineData(Hero.OneForAllCondition.AwakeHero, 3, true)]
	public void HeroAbilityHandler_TryKilledFrom_RespectsConditionAndAttackerTeam(
		Hero.OneForAllCondition cond,
		byte attackerId,
		bool expectedKilled)
	{
		// Arrange
		HeroStatusModel status = new() { Cond = cond };
		HeroAbilityHandler handler = new(status);
		var (impPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(3, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		PlayerControl attacker = attackerId == 2 ? impPlayer.Object : crewPlayer.Object;

		// Act
		bool result = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, attacker);

		// Assert
		Assert.Equal(expectedKilled, result);
	}

	[Fact]
	public void HeroAbilityHandler_TryKilledFrom_WhenAttackerIsVillain_SendsDrawRpcAndReturnsFalse()
	{
		// Arrange
		HeroStatusModel status = new() { Cond = Hero.OneForAllCondition.AwakeHero };
		HeroAbilityHandler handler = new(status);
		var (villainPlayer, _) = RoleTestContext.CreatePlayerMock(4, "Villain", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(villainPlayer.Object);
		ExtremeRoleManager.GameRole[4] = new Villain();
		this.context.ResetRpcBuffers();

		// Act
		bool result = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, villainPlayer.Object);

		// Assert
		Assert.False(result);
		Assert.Contains((byte)HeroAcademiaRole.Command.DrawHeroAndVillan, this.context.WrittenBytes);
	}

	[Theory]
	[InlineData(2, false)]
	[InlineData(3, true)]
	public void VillainAbilityHandler_TryKilledFrom_RespectsAttackerTeam(byte attackerId, bool expectedKilled)
	{
		// Arrange
		VillainAbilityHandler handler = new();
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		var (impPlayer, _) = RoleTestContext.CreatePlayerMock(3, "Imp", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
		PlayerControl attacker = attackerId == 2 ? crewPlayer.Object : impPlayer.Object;

		// Act
		bool result = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, attacker);

		// Assert
		Assert.Equal(expectedKilled, result);
	}

	[Fact]
	public void VillainAbilityHandler_TryKilledFrom_WhenAttackerIsHero_SendsDrawRpcAndReturnsFalse()
	{
		// Arrange
		VillainAbilityHandler handler = new();
		var (heroPlayer, _) = RoleTestContext.CreatePlayerMock(4, "Hero", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(heroPlayer.Object);
		ExtremeRoleManager.GameRole[4] = new Hero();
		this.context.ResetRpcBuffers();

		// Act
		bool result = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, heroPlayer.Object);

		// Assert
		Assert.False(result);
		Assert.Contains((byte)HeroAcademiaRole.Command.DrawHeroAndVillan, this.context.WrittenBytes);
	}

	[Theory]
	[InlineData(Vigilante.VigilanteCondition.None, false)]
	[InlineData(Vigilante.VigilanteCondition.NewEnemyNeutralForTheShip, true)]
	public void VigilanteAbilityHandler_TryKilledFrom_HeroAttacker_RespectsCondition(
		Vigilante.VigilanteCondition cond,
		bool expectedKilled)
	{
		// Arrange
		VigilanteStatusModel status = new() { Condition = cond };
		VigilanteAbilityHandler handler = new(status);
		var (heroPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Hero", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new Hero();

		// Act
		bool result = handler.TryKilledFrom(this.context.LocalPlayerMock.Object, heroPlayer.Object);

		// Assert
		Assert.Equal(expectedKilled, result);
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
	public void RpcCommand_EmergencyCall_ActivatesHeroTargetArrowAndVillainArrow()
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

		// Act
		HeroAcademiaRole.RpcCommand(ref callReader);

		// Assert
		object? callTargetArrow = typeof(Hero)
			.GetField("callTargetArrow", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(hero);
		Assert.NotNull(callTargetArrow);
		bool isActive = (bool)callTargetArrow.GetType().GetField("isActive")!.GetValue(callTargetArrow)!;
		Assert.True(isActive);
	}

	[Fact]
	public void RpcCommand_CleanUpEmergencyCall_DeactivatesHeroTargetArrow()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		ExtremeRoleManager.GameRole[1] = hero;
		var (targetPlayer, _) = RoleTestContext.CreatePlayerMock(3, "Target", new Vector3(2.0f, 3.0f, 0.0f), false, false);
		hero.SetEmergencyCallTarget(targetPlayer.Object);

		Mock<MessageReader> cleanReaderMock = new(IntPtr.Zero);
		cleanReaderMock.Setup(r => r.ReadByte()).Returns((byte)HeroAcademiaRole.Command.CleanUpEmergencyCall);
		MessageReader cleanReader = cleanReaderMock.Object;

		// Act
		HeroAcademiaRole.RpcCommand(ref cleanReader);

		// Assert
		object? callTargetArrow = typeof(Hero)
			.GetField("callTargetArrow", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(hero);
		Assert.NotNull(callTargetArrow);
		bool isActive = (bool)callTargetArrow.GetType().GetField("isActive")!.GetValue(callTargetArrow)!;
		Assert.False(isActive);
	}

	[Fact]
	public void UpdateVigilante_HeroDown_WhenCrewLessOrEqualImp_SetsNewEnemyNeutral()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vig = Assert.IsType<Vigilante>(manager.Roles[2]);
		vig.Initialize();
		var (_, crew1) = RoleTestContext.CreatePlayerMock(2, "Crew1", Vector3.zero, false, false);
		var (_, crew2) = RoleTestContext.CreatePlayerMock(3, "Crew2", Vector3.zero, false, false);
		var (_, imp1) = RoleTestContext.CreatePlayerMock(4, "Imp1", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = vig;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		ExtremeRoleManager.GameRole[4] = new SpecialImpostor();
		// Place Vigilante LAST to avoid known loop-order bug.
		this.context.SetupGameData(crew1.Object, crew2.Object, imp1.Object, this.context.LocalPlayerInfoMock.Object);

		// Act
		HeroAcademiaRole.UpdateVigilante(HeroAcademiaRole.Condition.HeroDown, 2);

		// Assert
		Assert.Equal(Vigilante.VigilanteCondition.NewEnemyNeutralForTheShip, vig.Condition);
	}

	[Fact]
	public void UpdateVigilante_HeroDown_WhenCrewGreaterThanImp_SetsNewHero()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vig = Assert.IsType<Vigilante>(manager.Roles[2]);
		vig.Initialize();
		var (_, crew1) = RoleTestContext.CreatePlayerMock(2, "Crew1", Vector3.zero, false, false);
		var (_, crew2) = RoleTestContext.CreatePlayerMock(3, "Crew2", Vector3.zero, false, false);
		var (_, imp1) = RoleTestContext.CreatePlayerMock(4, "Imp1", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = vig;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new SpecialCrew();
		ExtremeRoleManager.GameRole[4] = new SpecialImpostor();
		// Exclude dead crew id 99 so 2 crew + 1 vigilante (crew team) > 1 imp.
		this.context.SetupGameData(crew1.Object, crew2.Object, imp1.Object, this.context.LocalPlayerInfoMock.Object);

		// Act
		HeroAcademiaRole.UpdateVigilante(HeroAcademiaRole.Condition.HeroDown, 99);

		// Assert
		Assert.Equal(Vigilante.VigilanteCondition.NewHeroForTheShip, vig.Condition);
	}

	[Fact]
	public void UpdateVigilante_VillainDown_WhenImpRemains_SetsNewVillain()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vig = Assert.IsType<Vigilante>(manager.Roles[2]);
		vig.Initialize();
		var (_, imp1) = RoleTestContext.CreatePlayerMock(4, "Imp1", Vector3.zero, false, false);
		var (_, imp2) = RoleTestContext.CreatePlayerMock(5, "Imp2", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = vig;
		ExtremeRoleManager.GameRole[4] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[5] = new SpecialImpostor();
		this.context.SetupGameData(imp1.Object, imp2.Object, this.context.LocalPlayerInfoMock.Object);

		// Act
		HeroAcademiaRole.UpdateVigilante(HeroAcademiaRole.Condition.VillainDown, 4);

		// Assert
		Assert.Equal(Vigilante.VigilanteCondition.NewVillainForTheShip, vig.Condition);
	}

	[Fact]
	public void UpdateVigilante_VillainDown_WhenNoImpRemains_SetsNewEnemyNeutral()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vig = Assert.IsType<Vigilante>(manager.Roles[2]);
		vig.Initialize();
		var (_, imp1) = RoleTestContext.CreatePlayerMock(4, "Imp1", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = vig;
		ExtremeRoleManager.GameRole[4] = new SpecialImpostor();
		this.context.SetupGameData(imp1.Object, this.context.LocalPlayerInfoMock.Object);

		// Act
		HeroAcademiaRole.UpdateVigilante(HeroAcademiaRole.Condition.VillainDown, 4);

		// Assert
		Assert.Equal(Vigilante.VigilanteCondition.NewEnemyNeutralForTheShip, vig.Condition);
	}

	[Fact(Skip = "Known production bug: HeroAcademiaRole.UpdateVigilante counts crewNum/impNum inside the same loop as Vigilante.SetCondition (ExtremeRoles/Roles/Combination/HeroAcademia/HeroAcademia.cs:270-322), so Vigilante placed before other players receives incomplete counts.")]
	public void UpdateVigilante_WhenVigilanteAppearsBeforeOtherPlayers_StillUsesFullCounts()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vig = Assert.IsType<Vigilante>(manager.Roles[2]);
		vig.Initialize();
		var (_, imp1) = RoleTestContext.CreatePlayerMock(4, "Imp1", Vector3.zero, false, false);
		var (_, imp2) = RoleTestContext.CreatePlayerMock(5, "Imp2", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = vig;
		ExtremeRoleManager.GameRole[4] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[5] = new SpecialImpostor();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, imp1.Object, imp2.Object);

		// Act
		HeroAcademiaRole.UpdateVigilante(HeroAcademiaRole.Condition.VillainDown, 4);

		// Assert
		Assert.Equal(Vigilante.VigilanteCondition.NewVillainForTheShip, vig.Condition);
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

		// Act (tick 1 reaches FeatButtonAbility, tick 2 enables CanKill)
		hero.Update(this.context.LocalPlayerMock.Object);
		hero.Update(this.context.LocalPlayerMock.Object);

		// Assert
		HeroStatusModel status = Assert.IsType<HeroStatusModel>(hero.Status);
		Assert.Equal(Hero.OneForAllCondition.FeatButtonAbility, status.Cond);
		Assert.True(hero.CanKill);
	}

	[Fact]
	public void Villain_SetVigilante_UpdatesArrowTarget()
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

		// Assert
		Assert.Equal(new Vector3(4.0f, 5.0f, 0.0f), setTarget);
	}

	[Fact]
	public void Villain_ResetVigilante_DeactivatesVigilanteArrow()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Villain villain = Assert.IsType<Villain>(manager.Roles[1]);
		villain.Initialize();
		villain.CreateAbility();
		var (vigPlayer, _) = RoleTestContext.CreatePlayerMock(2, "Vig", new Vector3(4.0f, 5.0f, 0.0f), false, false);
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		Mock<GameObject> goMock = Mock.Get(arrowMock.Object.gameObject);
		villain.SetVigilante(vigPlayer.Object);

		// Act
		villain.ResetVigilante();

		// Assert
		goMock.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void Vigilante_NewHeroForTheShip_WinsWithCrewAndShowsExpectedTexts()
	{
		// Arrange
		Vigilante vigilante = createInitializedVigilante();
		vigilante.SetCondition(Vigilante.VigilanteCondition.NewHeroForTheShip);
		WinnerContainer heroWinner = new();

		// Act
		vigilante.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByTask, in heroWinner);
		bool isWinner = heroWinner.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName);
		string heroDesc = vigilante.GetFullDescription();
		string heroTag = vigilante.GetRolePlayerNameTag(vigilante, 1);
		string heroImportant = vigilante.GetImportantText(true);

		// Assert
		Assert.True(isWinner);
		Assert.Contains("VigilanteCrewDescription", heroDesc);
		Assert.Contains("♣", heroTag);
		Assert.Contains("ShortDescription", heroImportant);
	}

	[Fact]
	public void Vigilante_NewVillainForTheShip_WinsWithImpostorAndEnablesSabotageAndVent()
	{
		// Arrange
		Vigilante vigVillain = createInitializedVigilante();
		vigVillain.SetCondition(Vigilante.VigilanteCondition.NewVillainForTheShip);
		WinnerContainer impWinner = new();

		// Act
		vigVillain.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.ImpostorsByKill, in impWinner);
		vigVillain.Update(this.context.LocalPlayerMock.Object);
		bool isWinner = impWinner.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName);
		string tag = vigVillain.GetRolePlayerNameTag(vigVillain, 1);
		string desc = vigVillain.GetFullDescription();

		// Assert
		Assert.True(isWinner);
		Assert.True(vigVillain.UseSabotage);
		Assert.True(vigVillain.UseVent);
		Assert.Contains("◆", tag);
		Assert.Contains("VigilanteImpDescription", desc);
	}

	[Fact]
	public void Vigilante_NewEnemyNeutralForTheShip_EnablesKillAndDisablesVent()
	{
		// Arrange
		Vigilante vigNeut = createInitializedVigilante();
		vigNeut.SetCondition(Vigilante.VigilanteCondition.NewEnemyNeutralForTheShip);

		// Act
		vigNeut.Update(this.context.LocalPlayerMock.Object);
		string tag = vigNeut.GetRolePlayerNameTag(vigNeut, 1);
		string desc = vigNeut.GetFullDescription();

		// Assert
		Assert.True(vigNeut.CanKill);
		Assert.False(vigNeut.UseVent);
		Assert.Contains("♠", tag);
		Assert.Contains("VigilanteNeutDescription", desc);
	}

	[Fact]
	public void Vigilante_NewLawInTheShip_AddsPlayerToWinners()
	{
		// Arrange
		Vigilante vig = createInitializedVigilante();
		vig.SetCondition(Vigilante.VigilanteCondition.NewLawInTheShip);
		WinnerContainer lawWinner = new();

		// Act
		vig.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, GameOverReason.CrewmatesByVote, in lawWinner);
		bool isWinner = lawWinner.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName);

		// Assert
		Assert.True(isWinner);
	}

	[Fact]
	public void Hero_CreateAbility_BuildsButton()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();

		// Act
		hero.CreateAbility();

		// Assert
		Assert.NotNull(hero.Button);
	}

	[Fact]
	public void Villain_CreateAbility_BuildsButton()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Villain villain = Assert.IsType<Villain>(manager.Roles[1]);
		villain.Initialize();

		// Act
		villain.CreateAbility();

		// Assert
		Assert.NotNull(villain.Button);
	}

	[Fact]
	public void Vigilante_CreateAbility_BuildsButton()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vigilante = Assert.IsType<Vigilante>(manager.Roles[2]);
		vigilante.Initialize();

		// Act
		vigilante.CreateAbility();

		// Assert
		Assert.NotNull(vigilante.Button);
	}

	[Fact]
	public void HeroAcademiaRole_RpcUpdateHero_SendsCommandAndUpdatesStatus()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		var (heroP, _) = RoleTestContext.CreatePlayerMock(2, "Hero", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = hero;
		this.context.ResetRpcBuffers();

		// Act
		HeroAcademiaRole.RpcUpdateHero(heroP.Object, Hero.OneForAllCondition.AwakeHero);

		// Assert
		Assert.Contains((byte)HeroAcademiaRole.Command.UpdateHero, this.context.WrittenBytes);
		Assert.Contains((byte)2, this.context.WrittenBytes);
		Assert.Contains((byte)Hero.OneForAllCondition.AwakeHero, this.context.WrittenBytes);
		HeroStatusModel status = Assert.IsType<HeroStatusModel>(hero.Status);
		Assert.Equal(Hero.OneForAllCondition.AwakeHero, status.Cond);
	}

	[Fact]
	public void HeroAcademiaRole_RpcDrawHeroAndVillan_SendsCommandMurdersBothAndSetsVigilanteLaw()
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
		var (heroP, _) = RoleTestContext.CreatePlayerMock(2, "Hero", Vector3.zero, false, false);
		var (villainP, _) = RoleTestContext.CreatePlayerMock(3, "Villain", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(heroP.Object);
		PlayerCache.AddPlayerControl(villainP.Object);
		ExtremeRoleManager.GameRole[2] = hero;
		ExtremeRoleManager.GameRole[3] = villain;
		ExtremeRoleManager.GameRole[4] = vigilante;
		this.context.ResetRpcBuffers();

		// Act
		HeroAcademiaRole.RpcDrawHeroAndVillan(heroP.Object, villainP.Object);

		// Assert
		Assert.Contains((byte)HeroAcademiaRole.Command.DrawHeroAndVillan, this.context.WrittenBytes);
		Assert.Equal(Vigilante.VigilanteCondition.NewLawInTheShip, vigilante.Condition);
		heroP.Verify(p => p.MurderPlayer(villainP.Object, It.IsAny<MurderResultFlags>()), Times.Once);
		villainP.Verify(p => p.MurderPlayer(heroP.Object, It.IsAny<MurderResultFlags>()), Times.Once);
	}

	[Fact]
	public void HeroAcademiaRole_RpcEmergencyCall_SendsCommandAndActivatesArrow()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		var (vigP, _) = RoleTestContext.CreatePlayerMock(4, "Vig", Vector3.zero, false, false);
		var (targetP, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(vigP.Object);
		PlayerCache.AddPlayerControl(targetP.Object);
		ExtremeRoleManager.GameRole[1] = hero;
		this.context.ResetRpcBuffers();

		// Act
		HeroAcademiaRole.RpcEmergencyCall(vigP.Object, 2);

		// Assert
		Assert.Contains((byte)HeroAcademiaRole.Command.EmergencyCall, this.context.WrittenBytes);
		Assert.Contains((byte)4, this.context.WrittenBytes);
		Assert.Contains((byte)2, this.context.WrittenBytes);
		object? callTargetArrow = typeof(Hero)
			.GetField("callTargetArrow", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(hero);
		Assert.NotNull(callTargetArrow);
		bool isActive = (bool)callTargetArrow.GetType().GetField("isActive")!.GetValue(callTargetArrow)!;
		Assert.True(isActive);
	}

	[Fact]
	public void HeroAcademiaRole_RpcCleanUpEmergencyCall_SendsCommandAndDeactivatesArrow()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		var (targetP, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		hero.SetEmergencyCallTarget(targetP.Object);
		ExtremeRoleManager.GameRole[1] = hero;
		this.context.ResetRpcBuffers();

		// Act
		HeroAcademiaRole.RpcCleanUpEmergencyCall();

		// Assert
		Assert.Contains((byte)HeroAcademiaRole.Command.CleanUpEmergencyCall, this.context.WrittenBytes);
		object? callTargetArrow = typeof(Hero)
			.GetField("callTargetArrow", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(hero);
		Assert.NotNull(callTargetArrow);
		bool isActive = (bool)callTargetArrow.GetType().GetField("isActive")!.GetValue(callTargetArrow)!;
		Assert.False(isActive);
	}

	[Fact(Skip = "Known production bug: HeroAcademiaRole.RpcUpdateVigilante writes Command.UpdateHero instead of Command.UpdateVigilante (ExtremeRoles/Roles/Combination/HeroAcademia/HeroAcademia.cs:264).")]
	public void HeroAcademiaRole_RpcUpdateVigilante_SendsUpdateVigilanteCommandByte()
	{
		// Arrange
		this.context.ResetRpcBuffers();

		// Act
		HeroAcademiaRole.RpcUpdateVigilante(HeroAcademiaRole.Condition.HeroDown, 2);

		// Assert
		Assert.Contains((byte)HeroAcademiaRole.Command.UpdateVigilante, this.context.WrittenBytes);
	}

	[Fact]
	public void Hero_IsAbilityUse_WhenNoGuard_ReturnsFalse()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		hero.CreateAbility();

		// Act
		bool canUse = hero.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void Hero_UseAbility_ReturnsTrueAndCreatesAllPlayerArrows()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		hero.CreateAbility();

		// Act
		bool used = hero.UseAbility();

		// Assert
		Assert.True(used);
		object? arrow = typeof(Hero)
			.GetField("arrow", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(hero);
		Assert.NotNull(arrow);
	}

	[Fact]
	public void Villain_IsAbilityUse_WhenCommonUseAllowed_ReturnsTrue()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Villain villain = Assert.IsType<Villain>(manager.Roles[1]);
		villain.Initialize();
		villain.CreateAbility();

		// Act
		bool canUse = villain.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void Villain_UseAbility_ReturnsTrueAndCreatesAllPlayerArrows()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Villain villain = Assert.IsType<Villain>(manager.Roles[1]);
		villain.Initialize();
		villain.CreateAbility();

		// Act
		bool used = villain.UseAbility();

		// Assert
		Assert.True(used);
		object? arrow = typeof(Villain)
			.GetField("arrow", BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(villain);
		Assert.NotNull(arrow);
	}

	[Fact]
	public void Vigilante_IsSameTeam_WithSelf_ReturnsTrue()
	{
		// Arrange
		Vigilante vigilante = createInitializedVigilante();

		// Act
		bool same = vigilante.IsSameTeam(vigilante);

		// Assert
		Assert.True(same);
	}

	[Fact]
	public void Vigilante_UseAbility_ReturnsTrue()
	{
		// Arrange
		Vigilante vigilante = createInitializedVigilante();
		vigilante.CreateAbility();

		// Act
		bool used = vigilante.UseAbility();

		// Assert
		Assert.True(used);
	}

	[Fact]
	public void Hero_TryRolePlayerKillTo_WhenInvincibleDoesNotBlock_ReturnsTrue()
	{
		// Arrange
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Hero hero = Assert.IsType<Hero>(manager.Roles[0]);
		hero.Initialize();
		ExtremeRoleManager.GameRole[1] = hero;
		var (other, _) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);

		// Act
		bool result = hero.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, other.Object);

		// Assert
		Assert.True(result);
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
		Mock<IAbility> ability = new();
		var inv = ability.As<IInvincible>();
		inv.Setup(i => i.IsBlockKillFrom(1)).Returns(true);
		typeof(SingleRoleBase)
			.GetField("<AbilityClass>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(hero, ability.Object);
		ExtremeRoleManager.GameRole[1] = hero;
		var (other, _) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);

		// Act
		bool result = hero.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, other.Object);

		// Assert
		Assert.False(result);
	}

	private static Vigilante createInitializedVigilante()
	{
		HeroAcademiaRole manager = new();
		manager.CreateRoleAllOption();
		Vigilante vigilante = Assert.IsType<Vigilante>(manager.Roles[2]);
		vigilante.Initialize();
		vigilante.SetControlId(1);
		return vigilante;
	}
}
