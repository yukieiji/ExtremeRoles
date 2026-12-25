using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination.InvestigatorOffice;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class InvestigatorOfficeTests : IDisposable
{
	private readonly RoleTestContext context;

	public InvestigatorOfficeTests()
	{
		ExtremeRoles.GameMode.ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void InvestigatorOfficeManager_CreateOption_ContainsAllOfficeRoles()
	{
		// Arrange
		InvestigatorOfficeManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Investigator);
		Assert.Contains(manager.Roles, r => r.Core.Id == ExtremeRoleId.Assistant);
		Assert.NotNull(manager.Loader);
	}

	[Fact]
	public void CrimeProgressUpdator_UsesAssistantTimeWhenReporterIsAssistant()
	{
		// Arrange
		CrimeInfo crime = new(
			2, 3, Vector2.zero, DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
			1.0f, ExtremeRoleType.Impostor, ExtremeRoleId.SpecialImpostor, AmongUs.GameOptions.RoleTypes.Impostor);
		Investigator.ProgressCrimeInfo info = new(crime, 4);
		ExtremeRoleManager.GameRole[4] = new Assistant();
		Investigator.CrimeProgressUpdator updator = new(2.0f, 6.0f);

		// Act
		updator.Info = info;
		bool beforeDone = updator.TryUpdate(1.0f);
		bool whenDone = updator.TryUpdate(1.0f);

		// Assert
		Assert.False(beforeDone);
		Assert.True(whenDone);
		Assert.Equal(Investigator.SearchCond.FindKillTime, info.Progress);
	}

	[Fact]
	public void CrimeProgressUpdator_UsesRegularTimeWhenReporterIsNotAssistant()
	{
		// Arrange
		CrimeInfo crime = new(
			2, 3, Vector2.zero, DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
			1.0f, ExtremeRoleType.Impostor, ExtremeRoleId.SpecialImpostor, AmongUs.GameOptions.RoleTypes.Impostor);
		Investigator.ProgressCrimeInfo info = new(crime, 5);
		ExtremeRoleManager.GameRole[5] = new SpecialCrew();
		Investigator.CrimeProgressUpdator updator = new(2.0f, 6.0f);

		// Act
		updator.Info = info;
		bool afterTwoSeconds = updator.TryUpdate(2.0f);
		bool afterSixSeconds = updator.TryUpdate(4.0f);

		// Assert
		Assert.False(afterTwoSeconds);
		Assert.True(afterSixSeconds);
		Assert.Equal(Investigator.SearchCond.FindKillTime, info.Progress);
	}

	[Fact]
	public void InvestigatorStatus_RecordsCrimeAndRetrievesItOnReport()
	{
		// Arrange
		var shipState = this.context.EnsureShipState();
		InvestigatorStatus status = new();
		var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "Killer", new Vector3(1.0f, 2.0f, 0.0f), false, false);
		killerInfo.SetupGet(i => i.Role).Returns(this.context.LocalRoleBehaviourMock.Object);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", new Vector3(4.0f, 5.0f, 0.0f), false, false);
		shipState.AddDeadInfo(victim.Object, DeathReason.Kill, killer.Object);
		ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();

		// Act
		status.AddCrime(killer.Object, victim.Object);
		status.Upate(3.5f);
		bool found = status.TryGetCrime(2, out CrimeInfo crime);
		bool notFound = status.TryGetCrime(99, out _);

		// Assert
		Assert.True(found);
		Assert.False(notFound);
		Assert.Equal((byte)3, crime.Killer);
		Assert.Equal((byte)2, crime.Target);
		Assert.Equal(ExtremeRoleType.Impostor, crime.KillerTeam);
		Assert.True(crime.ReportTime >= 3.5f);
	}

	[Fact]
	public void Assistant_HookMurderAndReport_LogsDeadBodyInfoToChatAndClears()
	{
		// Arrange
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		Assistant assistant = Assert.IsType<Assistant>(manager.Roles[1]);
		assistant.SetControlId(2);
		assistant.Initialize();
		ExtremeRoleManager.GameRole[1] = assistant;
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
		Moq.Mock<ChatController> chat = new(IntPtr.Zero);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);

		// Act
		assistant.HookMurderPlayer(killer.Object, victim.Object);
		assistant.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

		// Assert
		chat.Verify(c => c.AddChat(It.IsAny<PlayerControl>(), It.IsAny<string>()), Moq.Times.Once);
	}

	[Fact]
	public void Investigator_ExiledAction_UpgradesAliveAssistantToApprentice()
	{
		// Arrange
		this.context.EnsureShipState();
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		Investigator investigator = Assert.IsType<Investigator>(manager.Roles[0]);
		Assistant assistant = Assert.IsType<Assistant>(manager.Roles[1]);
		investigator.SetControlId(2);
		assistant.SetControlId(2);
		investigator.Initialize();
		assistant.Initialize();
		var (_, assistantInfo) = RoleTestContext.CreatePlayerMock(2, "Assistant", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, assistantInfo.Object);
		ExtremeRoleManager.GameRole[1] = investigator;
		ExtremeRoleManager.GameRole[2] = assistant;

		// Act
		investigator.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, ExtremeRoleManager.GameRole[2].Core.Id);
	}

	[Fact]
	public void Investigator_ProgressCrimeContainer_AddsFindsHidesShowsAndExpires()
	{
		// Arrange
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		var prevAnyNonTrig = MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance;
		var prevShipMask = MockConstantsget_ShipAndObjectsMaskHelper.Instance;
		var prevLayerMask = MockLayerMaskop_ImplicitHelper.Instance;
		Mock<MockPhysicsHelpersAnyNonTriggersBetweenHelper> anyNonTrig = new();
		anyNonTrig.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>())).Returns(false);
		MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = anyNonTrig.Object;
		Mock<MockLayerMaskop_ImplicitHelper> layerMask = new();
		layerMask.Setup(h => h.Invoke(It.IsAny<LayerMask>())).Returns(0);
		MockLayerMaskop_ImplicitHelper.Instance = layerMask.Object;
		Mock<MockConstantsget_ShipAndObjectsMaskHelper> shipMask = new();
		shipMask.Setup(h => h.Invoke()).Returns(new LayerMask());
		MockConstantsget_ShipAndObjectsMaskHelper.Instance = shipMask.Object;
		try
		{
			CrimeInfo crime = new(
				2, 3, new Vector2(1.0f, 0.0f), DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
				1.0f, ExtremeRoleType.Impostor, ExtremeRoleId.SpecialImpostor, AmongUs.GameOptions.RoleTypes.Impostor);
			Investigator.ProgressCrimeContainer container = new(1);

			// Act
			container.Add(crime, 4);
			bool foundNear = container.TryGetNearCrime(Vector2.zero, 2.0f, out var foundInfo);
			bool notFoundFar = container.TryGetNearCrime(new Vector2(20.0f, 20.0f), 1.0f, out _);
			container.HideArrow();
			container.ShowArrow();
			container.IncreseMeetingNum();
			bool stillPresent = container.TryGetNearCrime(Vector2.zero, 2.0f, out _);
			container.IncreseMeetingNum();
			bool expired = !container.TryGetNearCrime(Vector2.zero, 2.0f, out _);
			container.Add(crime, 4);
			container.Remove(2);
			bool removed = !container.TryGetNearCrime(Vector2.zero, 2.0f, out _);
			container.Add(crime, 4);
			container.Clear();
			bool cleared = !container.TryGetNearCrime(Vector2.zero, 2.0f, out _);

			// Assert
			Assert.True(foundNear);
			Assert.NotNull(foundInfo);
			Assert.False(notFoundFar);
			Assert.True(stillPresent);
			Assert.True(expired);
			Assert.True(removed);
			Assert.True(cleared);
			Assert.Equal(new Vector3(1.0f, 0.0f, 0.0f), arrowMock.Object.target);
		}
		finally
		{
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = prevAnyNonTrig!;
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = prevShipMask!;
			MockLayerMaskop_ImplicitHelper.Instance = prevLayerMask!;
		}
	}

	[Fact]
	public void Investigator_HookMurderBodyReportAndUpdate_RecordsAndSearchesCrime()
	{
		// Arrange
		var shipState = this.context.EnsureShipState();
		this.context.SetupArrowTemplate();
		var prevAnyNonTrig = MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance;
		var prevShipMask = MockConstantsget_ShipAndObjectsMaskHelper.Instance;
		var prevLayerMask = MockLayerMaskop_ImplicitHelper.Instance;
		Mock<MockPhysicsHelpersAnyNonTriggersBetweenHelper> anyNonTrig = new();
		anyNonTrig.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>())).Returns(false);
		MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = anyNonTrig.Object;
		Mock<MockLayerMaskop_ImplicitHelper> layerMask = new();
		layerMask.Setup(h => h.Invoke(It.IsAny<LayerMask>())).Returns(0);
		MockLayerMaskop_ImplicitHelper.Instance = layerMask.Object;
		Mock<MockConstantsget_ShipAndObjectsMaskHelper> shipMask = new();
		shipMask.Setup(h => h.Invoke()).Returns(new LayerMask());
		MockConstantsget_ShipAndObjectsMaskHelper.Instance = shipMask.Object;
		try
		{
			InvestigatorOfficeManager manager = new();
			manager.CreateRoleAllOption();
			Investigator investigator = Assert.IsType<Investigator>(manager.Roles[0]);
			investigator.SetControlId(2);
			investigator.Initialize();
			var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
			killerInfo.SetupGet(i => i.Role).Returns(this.context.LocalRoleBehaviourMock.Object);
			var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
			shipState.AddDeadInfo(victim.Object, DeathReason.Kill, killer.Object);
			ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
			ExtremeRoleManager.GameRole[2] = new SpecialCrew();
			ExtremeRoleManager.GameRole[1] = investigator;

			// Act
			investigator.HookMurderPlayer(killer.Object, victim.Object);
			investigator.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, victimInfo.Object);
			investigator.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);
			investigator.ResetOnMeetingStart();
			investigator.ResetOnMeetingEnd(null);
			investigator.Update(this.context.LocalPlayerMock.Object);

			// Assert
			Assert.NotNull(investigator.Status);
		}
		finally
		{
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = prevAnyNonTrig!;
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = prevShipMask!;
			MockLayerMaskop_ImplicitHelper.Instance = prevLayerMask!;
		}
	}

	[Fact]
	public void Assistant_HookReportButton_ClearsRecordedDeadBodyInfo_AndHooksUpgradeInvestigator()
	{
		// Arrange
		this.context.EnsureShipState();
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		Investigator investigator = Assert.IsType<Investigator>(manager.Roles[0]);
		Assistant assistant = Assert.IsType<Assistant>(manager.Roles[1]);
		investigator.SetControlId(2);
		assistant.SetControlId(2);
		investigator.Initialize();
		assistant.Initialize();
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
		var (_, invInfo) = RoleTestContext.CreatePlayerMock(4, "Inv", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, invInfo.Object, victimInfo.Object);
		ExtremeRoleManager.GameRole[1] = assistant;
		ExtremeRoleManager.GameRole[4] = investigator;
		Mock<ChatController> chat = new(IntPtr.Zero);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);

		// Act
		assistant.HookMurderPlayer(killer.Object, victim.Object);
		assistant.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);
		assistant.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, victimInfo.Object);
		assistant.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		chat.Verify(c => c.AddChat(It.IsAny<PlayerControl>(), It.IsAny<string>()), Times.Never);
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, ExtremeRoleManager.GameRole[4].Core.Id);
	}

	[Fact]
	public void Investigator_ShowSearchResultText_AndSearchCrime_HandleAllSearchConditions()
	{
		// Arrange
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		Investigator investigator = Assert.IsType<Investigator>(manager.Roles[0]);
		investigator.SetControlId(2);
		investigator.Initialize();
		var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "KillerName", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("KillerName");
		killerInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(killer.Object);

		var showMethod = typeof(Investigator).GetMethod("showSearchResultText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
		CrimeInfo crime = new(
			2, 3, Vector2.zero, DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
			5.0f, ExtremeRoleType.Impostor, ExtremeRoleId.VanillaRole, AmongUs.GameOptions.RoleTypes.Impostor);

		// Act
		showMethod.Invoke(investigator, [Investigator.SearchCond.FindKillTime, crime]);
		showMethod.Invoke(investigator, [Investigator.SearchCond.FindReportTime, crime]);
		showMethod.Invoke(investigator, [Investigator.SearchCond.FindReson, crime]);
		showMethod.Invoke(investigator, [Investigator.SearchCond.FindTeam, crime]);
		showMethod.Invoke(investigator, [Investigator.SearchCond.FindRole, crime]);
		showMethod.Invoke(investigator, [Investigator.SearchCond.FindName, crime]);

		// Assert
		Assert.NotNull(investigator.Status);
	}

	[Fact]
	public void Investigator_Update_WhenStandingStillNearCrime_StartsAndAdvancesSearch()
	{
		// Arrange
		var shipState = this.context.EnsureShipState();
		this.context.SetupArrowTemplate();
		var prevAnyNonTrig = MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance;
		var prevShipMask = MockConstantsget_ShipAndObjectsMaskHelper.Instance;
		var prevLayerMask = MockLayerMaskop_ImplicitHelper.Instance;
		Mock<MockPhysicsHelpersAnyNonTriggersBetweenHelper> anyNonTrig = new();
		anyNonTrig.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>())).Returns(false);
		MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = anyNonTrig.Object;
		Mock<MockLayerMaskop_ImplicitHelper> layerMask = new();
		layerMask.Setup(h => h.Invoke(It.IsAny<LayerMask>())).Returns(0);
		MockLayerMaskop_ImplicitHelper.Instance = layerMask.Object;
		Mock<MockConstantsget_ShipAndObjectsMaskHelper> shipMask = new();
		shipMask.Setup(h => h.Invoke()).Returns(new LayerMask());
		MockConstantsget_ShipAndObjectsMaskHelper.Instance = shipMask.Object;
		var prevDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(10.0f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		try
		{
			InvestigatorOfficeManager manager = new();
			manager.CreateRoleAllOption();
			Investigator investigator = Assert.IsType<Investigator>(manager.Roles[0]);
			investigator.SetControlId(2);
			investigator.Initialize();
			var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
			killerInfo.SetupGet(i => i.Role).Returns(this.context.LocalRoleBehaviourMock.Object);
			var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
			shipState.AddDeadInfo(victim.Object, DeathReason.Kill, killer.Object);
			ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
			ExtremeRoleManager.GameRole[2] = new SpecialCrew();
			investigator.HookMurderPlayer(killer.Object, victim.Object);
			investigator.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

			Mock<TMPro.TextMeshPro> searchText = new(IntPtr.Zero);
			Mock<GameObject> searchGo = new(IntPtr.Zero);
			searchGo.Setup(g => g.SetActive(It.IsAny<bool>()));
			searchText.SetupGet(t => t.gameObject).Returns(searchGo.Object);
			searchText.SetupProperty(t => t.text);
			typeof(Investigator)
				.GetField("searchText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.SetValue(investigator, searchText.Object);

			// Act (tick 1 enters search mode, tick 2 advances progress)
			investigator.Update(this.context.LocalPlayerMock.Object);
			investigator.Update(this.context.LocalPlayerMock.Object);

			// Assert
			searchGo.Verify(g => g.SetActive(true), Times.AtLeastOnce);
		}
		finally
		{
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = prevAnyNonTrig!;
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = prevShipMask!;
			MockLayerMaskop_ImplicitHelper.Instance = prevLayerMask!;
			MockTimeget_deltaTimeHelper.Instance = prevDelta!;
		}
	}

	[Fact]
	public void Investigator_RolePlayerKilledAndAllReset_UpgradeAssistant()
	{
		// Arrange
		this.context.EnsureShipState();
		this.context.SetupArrowTemplate();
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		Investigator investigator = Assert.IsType<Investigator>(manager.Roles[0]);
		Assistant assistant = Assert.IsType<Assistant>(manager.Roles[1]);
		investigator.SetControlId(2);
		assistant.SetControlId(2);
		investigator.Initialize();
		assistant.Initialize();
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		var (_, assistantInfo) = RoleTestContext.CreatePlayerMock(2, "Assistant", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, assistantInfo.Object);
		ExtremeRoleManager.GameRole[1] = investigator;
		ExtremeRoleManager.GameRole[2] = assistant;

		// Act
		investigator.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		ExtremeRoleManager.GameRole[2] = assistant;
		investigator.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, ExtremeRoleManager.GameRole[2].Core.Id);
	}
}
