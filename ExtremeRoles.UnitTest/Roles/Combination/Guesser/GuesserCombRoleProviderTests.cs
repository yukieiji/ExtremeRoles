using System;

using Xunit;

using ExtremeRoles.Module.CustomOption.Implemented;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Combination.Guesser;
using ExtremeRoles.Roles.Combination.InvestigatorOffice;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Guesser;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class GuesserCombRoleProviderTests : IDisposable
{
	private readonly RoleTestContext context;

	public GuesserCombRoleProviderTests()
	{
		this.context = new RoleTestContext();
		try
		{
			MockSetupHelper.SetupPaletteHelpers();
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
	public void ProcessFlexibleMultiAssign_WhenAssignImpFalse_AddsSameTeamTargets()
	{
		// Arrange
		GuesserRoleInfoContainer container = new();
		container.AddSeparatedRoleId(ExtremeRoleType.Crewmate, ExtremeRoleId.Sheriff);

		// Act
		GuesserCombRoleProvider.ProcessFlexibleMultiAssign(
			container,
			ExtremeRoleId.Lover,
			ExtremeRoleType.Crewmate,
			isAssignImp: false);

		// Assert
		Assert.Single(container.Result);
		Assert.Equal(ExtremeRoleId.Lover, container.Result[0].Id);
		Assert.Equal(ExtremeRoleId.Sheriff, container.Result[0].AnothorId);
		Assert.Equal(ExtremeRoleType.Crewmate, container.Result[0].Team);
	}

	[Fact]
	public void ProcessFlexibleMultiAssign_WhenAssignImpTrue_AddsCrewmateAndImpostorTargets()
	{
		// Arrange
		GuesserRoleInfoContainer container = new();
		container.AddSeparatedRoleId(ExtremeRoleType.Crewmate, ExtremeRoleId.Sheriff);
		container.AddSeparatedRoleId(ExtremeRoleType.Impostor, ExtremeRoleId.Assassin);

		// Act
		GuesserCombRoleProvider.ProcessFlexibleMultiAssign(
			container,
			ExtremeRoleId.Lover,
			ExtremeRoleType.Crewmate,
			isAssignImp: true);

		// Assert
		Assert.Equal(2, container.Result.Count);
		Assert.Equal(ExtremeRoleId.Sheriff, container.Result[0].AnothorId);
		Assert.Equal(ExtremeRoleType.Crewmate, container.Result[0].Team);
		Assert.Equal(ExtremeRoleId.Assassin, container.Result[1].AnothorId);
		Assert.Equal(ExtremeRoleType.Impostor, container.Result[1].Team);
	}

	[Fact]
	public void SingleAssignCombRole_WhenInvestigatorOffice_AddsInvestigatorApprentice()
	{
		// Arrange
		GuesserRoleInfoContainer container = new();

		// Act
		GuesserCombRoleProvider.ProcessSingleAssignCombRole(
			container,
			(byte)CombinationRoleType.InvestigatorOffice,
			new InvestigatorOfficeManager());

		// Assert
		Assert.Equal(3, container.Result.Count);
		Assert.Equal(ExtremeRoleId.Investigator, container.Result[0].Id);
		Assert.Equal(ExtremeRoleId.Assistant, container.Result[1].Id);
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, container.Result[2].Id);
		Assert.Equal(ExtremeRoleType.Crewmate, container.Result[2].Team);
	}

	[Theory]
	[InlineData((byte)CombinationRoleType.InvestigatorOffice, true)]
	[InlineData((byte)CombinationRoleType.Lover, false)]
	public void IsInvestigatorOffice_ReturnsExpectedResult(byte checkId, bool expected)
	{
		// Act
		bool result = GuesserCombRoleProvider.IsInvestigatorOffice(checkId);

		// Assert
		Assert.Equal(expected, result);
	}

	[Fact]
	public void ProcessMultiAssignCombRole_WhenInvestigatorOffice_AddsInvestigatorApprentice()
	{
		// Arrange
		GuesserRoleInfoContainer container = new();
		container.AddSeparatedRoleId(ExtremeRoleType.Crewmate, ExtremeRoleId.Sheriff);

		// Act
		GuesserCombRoleProvider.ProcessMultiAssignCombRole(
			container,
			(byte)CombinationRoleType.InvestigatorOffice,
			new InvestigatorOfficeManager());

		// Assert
		Assert.Equal(3, container.Result.Count);
		Assert.Equal(ExtremeRoleId.Investigator, container.Result[0].Id);
		Assert.Equal(ExtremeRoleId.Assistant, container.Result[1].Id);
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, container.Result[2].Id);
	}

	[Fact]
	public void ProcessFlexibleCombRole_WhenJackalOnAndLover_AddsJackalLoverSidekick()
	{
		// Arrange
		GuesserRoleInfoContainer container = new();
		LoverManager flexMng = new();
		GuesserNormalRoleAssignState assignState = new()
		{
			IsJackalOn = true,
			IsJackalForceReplaceLover = false,
		};

		// Act
		GuesserCombRoleProvider.ProcessFlexibleCombRole(
			container,
			flexMng,
			multiAssign: false,
			assignState: assignState);

		// Assert
		Assert.Equal(2, container.Result.Count);
		Assert.Equal(ExtremeRoleId.Lover, container.Result[0].Id);
		Assert.Equal(ExtremeRoleId.Lover, container.Result[1].Id);
		Assert.Equal(ExtremeRoleId.Sidekick, container.Result[1].AnothorId);
		Assert.Equal(ExtremeRoleType.Neutral, container.Result[1].Team);
	}

	[Fact]
	public void ProcessCombRoleManager_WhenFlexibleMultiAssign_AddsMultiAssignEntries()
	{
		// Arrange
		GuesserRoleInfoContainer container = new();
		container.AddSeparatedRoleId(ExtremeRoleType.Crewmate, ExtremeRoleId.Sheriff);
		container.AddSeparatedRoleId(ExtremeRoleType.Impostor, ExtremeRoleId.Assassin);
		LoverManager loverManager = new();
		loverManager.CreateRoleAllOption();
		GuesserNormalRoleAssignState assignState = new();

		// Act
		GuesserCombRoleProvider.ProcessCombRoleManager(
			container,
			(byte)CombinationRoleType.Lover,
			loverManager,
			multiAssign: true,
			assignState);

		// Assert
		Assert.Single(container.Result);
		Assert.Equal(ExtremeRoleId.Lover, container.Result[0].Id);
		Assert.Equal(ExtremeRoleId.Sheriff, container.Result[0].AnothorId);
		Assert.Equal(ExtremeRoleType.Crewmate, container.Result[0].Team);
	}

	[Fact]
	public void ProcessCombRoleManager_WhenInvestigatorOfficeMultiAssign_AddsApprenticeWithCrewmateTarget()
	{
		// Arrange
		GuesserRoleInfoContainer container = new();
		container.AddSeparatedRoleId(ExtremeRoleType.Crewmate, ExtremeRoleId.Sheriff);
		GuesserNormalRoleAssignState assignState = new();

		// Act
		GuesserCombRoleProvider.ProcessCombRoleManager(
			container,
			(byte)CombinationRoleType.InvestigatorOffice,
			new InvestigatorOfficeManager(),
			multiAssign: true,
			assignState);

		// Assert
		Assert.Equal(3, container.Result.Count);
		Assert.All(container.Result, item => Assert.Equal(ExtremeRoleId.Sheriff, item.AnothorId));
		Assert.Contains(container.Result, item => item.Id == ExtremeRoleId.Investigator);
		Assert.Contains(container.Result, item => item.Id == ExtremeRoleId.Assistant);
		Assert.Contains(container.Result, item => item.Id == ExtremeRoleId.InvestigatorApprentice);
	}

	[Fact]
	public void ProcessCombRoleManager_WhenTraitorWithMultiAssignTrue_UsesSingleAssign()
	{
		// Arrange
		GuesserRoleInfoContainer container = new();
		container.AddSeparatedRoleId(ExtremeRoleType.Crewmate, ExtremeRoleId.Sheriff);
		TraitorManager traitorManager = new();
		traitorManager.CreateRoleAllOption();
		traitorManager.AssignSetUpInit(1);
		traitorManager.Roles.Add((MultiAssignRoleBase)traitorManager.BaseRole.Clone());
		GuesserNormalRoleAssignState assignState = new();

		// Act
		GuesserCombRoleProvider.ProcessCombRoleManager(
			container,
			(byte)CombinationRoleType.Traitor,
			traitorManager,
			multiAssign: true,
			assignState);

		// Assert
		Assert.Single(container.Result);
		Assert.Equal(ExtremeRoleId.Traitor, container.Result[0].Id);
		Assert.Equal(ExtremeRoleId.Null, container.Result[0].AnothorId);
	}

	[Fact]
	public void AddExRCombRoles_ScansRegisteredCombRoles_AddsOnlyEnabledRoles()
	{
		// Arrange
		ExtremeRoleManager.CreateCombinationRoleOptions();
		CombinationRoleManagerBase loverManager = ExtremeRoleManager.CombRole[(byte)CombinationRoleType.Lover];
		this.context.SetOptionSelection(loverManager.Loader, RoleCommonOption.SpawnRate, 1);
		this.context.SetOptionSelection(loverManager.Loader, RoleCommonOption.RoleNum, 1);
		this.context.SetOptionSelection(loverManager.Loader, CombinationRoleCommonOption.IsMultiAssign, 0);
		GuesserCombRoleProvider provider = new();
		GuesserRoleInfoContainer scanContainer = new();
		GuesserNormalRoleAssignState assignState = new();

		// Act
		provider.AddExRCombRoles(scanContainer, assignState);

		// Assert
		Assert.Single(scanContainer.Result);
		Assert.Equal(ExtremeRoleId.Lover, scanContainer.Result[0].Id);
		Assert.Equal(ExtremeRoleType.Crewmate, scanContainer.Result[0].Team);
	}
}
