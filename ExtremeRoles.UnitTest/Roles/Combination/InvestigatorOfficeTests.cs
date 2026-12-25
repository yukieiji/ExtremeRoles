using System;
using System.Reflection;

using AmongUs.GameOptions;
using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Performance;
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
	public void CrimeProgressUpdator_WhenReporterIsAssistantAndTimeInsufficient_ReturnsFalse()
	{
		// Arrange
		CrimeInfo crime = new(
			2, 3, Vector2.zero, DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
			1.0f, ExtremeRoleType.Impostor, ExtremeRoleId.SpecialImpostor, RoleTypes.Impostor);
		Investigator.ProgressCrimeInfo info = new(crime, 4);
		ExtremeRoleManager.GameRole[4] = new Assistant();
		Investigator.CrimeProgressUpdator updator = new(2.0f, 6.0f);
		updator.Info = info;

		// Act
		bool done = updator.TryUpdate(1.0f);

		// Assert
		Assert.False(done);
		Assert.Equal(Investigator.SearchCond.None, info.Progress);
	}

	[Fact]
	public void CrimeProgressUpdator_WhenReporterIsAssistantAndTimeMet_AdvancesProgress()
	{
		// Arrange
		CrimeInfo crime = new(
			2, 3, Vector2.zero, DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
			1.0f, ExtremeRoleType.Impostor, ExtremeRoleId.SpecialImpostor, RoleTypes.Impostor);
		Investigator.ProgressCrimeInfo info = new(crime, 4);
		ExtremeRoleManager.GameRole[4] = new Assistant();
		Investigator.CrimeProgressUpdator updator = new(2.0f, 6.0f);
		updator.Info = info;

		// Act
		bool done = updator.TryUpdate(2.0f);

		// Assert
		Assert.True(done);
		Assert.Equal(Investigator.SearchCond.FindKillTime, info.Progress);
	}

	[Fact]
	public void CrimeProgressUpdator_WhenReporterNotAssistantAndAssistantTimeElapsed_ReturnsFalse()
	{
		// Arrange
		CrimeInfo crime = new(
			2, 3, Vector2.zero, DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
			1.0f, ExtremeRoleType.Impostor, ExtremeRoleId.SpecialImpostor, RoleTypes.Impostor);
		Investigator.ProgressCrimeInfo info = new(crime, 5);
		ExtremeRoleManager.GameRole[5] = new SpecialCrew();
		Investigator.CrimeProgressUpdator updator = new(2.0f, 6.0f);
		updator.Info = info;

		// Act
		bool done = updator.TryUpdate(2.0f);

		// Assert
		Assert.False(done);
		Assert.Equal(Investigator.SearchCond.None, info.Progress);
	}

	[Fact]
	public void CrimeProgressUpdator_WhenReporterNotAssistantAndRegularTimeMet_AdvancesProgress()
	{
		// Arrange
		CrimeInfo crime = new(
			2, 3, Vector2.zero, DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
			1.0f, ExtremeRoleType.Impostor, ExtremeRoleId.SpecialImpostor, RoleTypes.Impostor);
		Investigator.ProgressCrimeInfo info = new(crime, 5);
		ExtremeRoleManager.GameRole[5] = new SpecialCrew();
		Investigator.CrimeProgressUpdator updator = new(2.0f, 6.0f);
		updator.Info = info;

		// Act
		bool done = updator.TryUpdate(6.0f);

		// Assert
		Assert.True(done);
		Assert.Equal(Investigator.SearchCond.FindKillTime, info.Progress);
	}

	[Fact]
	public void InvestigatorStatus_RecordsCrimeAndRetrievesItOnReport()
	{
		// Arrange
		ExtremeShipStatus shipState = this.context.EnsureShipState();
		InvestigatorStatus status = new();
		var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "Killer", new Vector3(1.0f, 2.0f, 0.0f), false, false);
		killerInfo.SetupGet(i => i.Role).Returns(this.context.LocalRoleBehaviourMock.Object);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", new Vector3(4.0f, 5.0f, 0.0f), false, false);
		shipState.AddDeadInfo(victim.Object, DeathReason.Kill, killer.Object);
		ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		status.AddCrime(killer.Object, victim.Object);
		status.Upate(3.5f);

		// Act
		bool found = status.TryGetCrime(2, out CrimeInfo crime);

		// Assert
		Assert.True(found);
		Assert.Equal((byte)3, crime.Killer);
		Assert.Equal((byte)2, crime.Target);
		Assert.Equal(ExtremeRoleType.Impostor, crime.KillerTeam);
		Assert.True(crime.ReportTime >= 3.5f);
	}

	[Fact]
	public void InvestigatorStatus_WhenCrimeIdUnknown_ReturnsFalse()
	{
		// Arrange
		InvestigatorStatus status = new();

		// Act
		bool found = status.TryGetCrime(99, out _);

		// Assert
		Assert.False(found);
	}

	[Fact]
	public void Assistant_HookMurderAndReport_LogsDeadBodyInfoToChat()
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
		Mock<ChatController> chat = new(IntPtr.Zero);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);
		assistant.HookMurderPlayer(killer.Object, victim.Object);

		// Act
		assistant.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

		// Assert
		chat.Verify(c => c.AddChat(It.IsAny<PlayerControl>(), It.IsAny<string>()), Times.Once);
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
	public void ProgressCrimeContainer_TryGetNearCrime_WhenWithinRange_FindsCrimeAndSetsArrowTarget()
	{
		// Arrange
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		withNoObstacles(() =>
		{
			CrimeInfo crime = createCrimeInfo(2, new Vector2(1.0f, 0.0f));
			Investigator.ProgressCrimeContainer container = new(1);
			container.Add(crime, 4);

			// Act
			bool found = container.TryGetNearCrime(Vector2.zero, 2.0f, out Investigator.ProgressCrimeInfo? foundInfo);

			// Assert
			Assert.True(found);
			Assert.NotNull(foundInfo);
			Assert.Equal(new Vector3(1.0f, 0.0f, 0.0f), arrowMock.Object.target);
		});
	}

	[Fact]
	public void ProgressCrimeContainer_TryGetNearCrime_WhenOutOfRange_ReturnsFalse()
	{
		// Arrange
		this.context.SetupArrowTemplate();
		withNoObstacles(() =>
		{
			CrimeInfo crime = createCrimeInfo(2, new Vector2(1.0f, 0.0f));
			Investigator.ProgressCrimeContainer container = new(1);
			container.Add(crime, 4);

			// Act
			bool found = container.TryGetNearCrime(new Vector2(20.0f, 20.0f), 1.0f, out _);

			// Assert
			Assert.False(found);
		});
	}

	[Fact]
	public void ProgressCrimeContainer_IncreseMeetingNum_ExpiresOnlyAfterMaxMeetingNum()
	{
		// Arrange
		this.context.SetupArrowTemplate();
		withNoObstacles(() =>
		{
			CrimeInfo crime = createCrimeInfo(2, new Vector2(1.0f, 0.0f));
			Investigator.ProgressCrimeContainer container = new(1);
			container.Add(crime, 4);
			container.IncreseMeetingNum();

			// Act
			container.IncreseMeetingNum();
			bool presentAfterSecond = container.TryGetNearCrime(Vector2.zero, 2.0f, out _);

			// Assert
			Assert.False(presentAfterSecond);
		});
	}

	[Fact]
	public void ProgressCrimeContainer_Remove_DeletesTargetCrime()
	{
		// Arrange
		this.context.SetupArrowTemplate();
		withNoObstacles(() =>
		{
			CrimeInfo crime = createCrimeInfo(2, new Vector2(1.0f, 0.0f));
			Investigator.ProgressCrimeContainer container = new(1);
			container.Add(crime, 4);

			// Act
			container.Remove(2);
			bool found = container.TryGetNearCrime(Vector2.zero, 2.0f, out _);

			// Assert
			Assert.False(found);
		});
	}

	[Fact]
	public void ProgressCrimeContainer_Clear_RemovesAllCrimes()
	{
		// Arrange
		this.context.SetupArrowTemplate();
		withNoObstacles(() =>
		{
			CrimeInfo crime = createCrimeInfo(2, new Vector2(1.0f, 0.0f));
			Investigator.ProgressCrimeContainer container = new(1);
			container.Add(crime, 4);

			// Act
			container.Clear();
			bool found = container.TryGetNearCrime(Vector2.zero, 2.0f, out _);

			// Assert
			Assert.False(found);
		});
	}

	[Fact]
	public void Investigator_HookMurderPlayer_RecordsCrimeInStatus()
	{
		// Arrange
		ExtremeShipStatus shipState = this.context.EnsureShipState();
		Investigator investigator = createInitializedInvestigator(2);
		var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		killerInfo.SetupGet(i => i.Role).Returns(this.context.LocalRoleBehaviourMock.Object);
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
		shipState.AddDeadInfo(victim.Object, DeathReason.Kill, killer.Object);
		ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();

		// Act
		investigator.HookMurderPlayer(killer.Object, victim.Object);

		// Assert
		InvestigatorStatus status = Assert.IsType<InvestigatorStatus>(investigator.Status);
		bool found = status.TryGetCrime(2, out CrimeInfo crime);
		Assert.True(found);
		Assert.Equal((byte)3, crime.Killer);
		Assert.Equal((byte)2, crime.Target);
	}

	[Fact]
	public void Investigator_HookBodyReport_MovesCrimeFromStatusToSearchContainer()
	{
		// Arrange
		ExtremeShipStatus shipState = this.context.EnsureShipState();
		Mock<ArrowBehaviour> arrowMock = this.context.SetupArrowTemplate();
		withNoObstacles(() =>
		{
			Investigator investigator = createInitializedInvestigator(2);
			var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
			killerInfo.SetupGet(i => i.Role).Returns(this.context.LocalRoleBehaviourMock.Object);
			var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", new Vector3(1.5f, 2.5f, 0.0f), true, false);
			shipState.AddDeadInfo(victim.Object, DeathReason.Kill, killer.Object);
			ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
			ExtremeRoleManager.GameRole[2] = new SpecialCrew();
			investigator.HookMurderPlayer(killer.Object, victim.Object);

			// Act
			investigator.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

			// Assert
			InvestigatorStatus status = Assert.IsType<InvestigatorStatus>(investigator.Status);
			bool found = status.TryGetCrime(2, out _);
			Assert.False(found);
			Assert.Equal(new Vector3(1.5f, 2.5f, 0.0f), arrowMock.Object.target);
		});
	}

	[Fact]
	public void Assistant_HookReportButton_ClearsRecordedDeadBodyInfo()
	{
		// Arrange
		this.context.EnsureShipState();
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		Assistant assistant = Assert.IsType<Assistant>(manager.Roles[1]);
		assistant.SetControlId(2);
		assistant.Initialize();
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
		ExtremeRoleManager.GameRole[1] = assistant;
		Mock<ChatController> chat = new(IntPtr.Zero);
		this.context.HudMock.SetupGet(h => h.Chat).Returns(chat.Object);
		assistant.HookMurderPlayer(killer.Object, victim.Object);

		// Act
		assistant.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);
		assistant.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

		// Assert
		chat.Verify(c => c.AddChat(It.IsAny<PlayerControl>(), It.IsAny<string>()), Times.Never);
	}

	[Fact]
	public void Assistant_ExiledAction_UpgradesAliveInvestigator()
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
		var (_, invInfo) = RoleTestContext.CreatePlayerMock(4, "Inv", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, invInfo.Object);
		ExtremeRoleManager.GameRole[1] = assistant;
		ExtremeRoleManager.GameRole[4] = investigator;

		// Act
		assistant.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, ExtremeRoleManager.GameRole[4].Core.Id);
	}

	[Theory]
	[InlineData(Investigator.SearchCond.FindKillTime, "FindKillTime")]
	[InlineData(Investigator.SearchCond.FindReportTime, "FindReportTime")]
	[InlineData(Investigator.SearchCond.FindReson, "FindReson")]
	[InlineData(Investigator.SearchCond.FindTeam, "FindTeam")]
	[InlineData(Investigator.SearchCond.FindRole, "FindRole")]
	[InlineData(Investigator.SearchCond.FindName, "FindName")]
	public void Investigator_ShowSearchResultText_DisplaysExpectedKeyText(Investigator.SearchCond cond, string expectedText)
	{
		// Arrange
		Investigator investigator = createInitializedInvestigator(2);
		var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "KillerName", Vector3.zero, false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("KillerName");
		killerInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		PlayerCache.AddPlayerControl(killer.Object);

		MethodInfo showMethod = typeof(Investigator).GetMethod("showSearchResultText", BindingFlags.NonPublic | BindingFlags.Instance)!;
		CrimeInfo crime = new(
			2, 3, Vector2.zero, DateTime.UtcNow, ExtremeShipStatus.PlayerStatus.Killed,
			5.0f, ExtremeRoleType.Impostor, ExtremeRoleId.VanillaRole, RoleTypes.Impostor);

		// Act
		showMethod.Invoke(investigator, [cond, crime]);

		// Assert
		Assert.Equal(expectedText, this.context.PopUpBodyMock.Object.text);
	}

	[Fact]
	public void Investigator_Update_WhenStandingStillNearCrime_StartsAndAdvancesSearch()
	{
		// Arrange
		ExtremeShipStatus shipState = this.context.EnsureShipState();
		this.context.SetupArrowTemplate();
		MockTimeget_deltaTimeHelper? prevDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(10.0f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		try
		{
			withNoObstacles(() =>
			{
				Investigator investigator = createInitializedInvestigator(2);
				var (killer, killerInfo) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
				killerInfo.SetupGet(i => i.Role).Returns(this.context.LocalRoleBehaviourMock.Object);
				var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, true, false);
				shipState.AddDeadInfo(victim.Object, DeathReason.Kill, killer.Object);
				ExtremeRoleManager.GameRole[3] = new SpecialImpostor();
				ExtremeRoleManager.GameRole[2] = new SpecialCrew();
				investigator.HookMurderPlayer(killer.Object, victim.Object);
				investigator.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

				Mock<TextMeshPro> searchText = new(IntPtr.Zero);
				Mock<GameObject> searchGo = new(IntPtr.Zero);
				searchGo.Setup(g => g.SetActive(It.IsAny<bool>()));
				searchText.SetupGet(t => t.gameObject).Returns(searchGo.Object);
				searchText.SetupProperty(t => t.text);
				typeof(Investigator)
					.GetField("searchText", BindingFlags.NonPublic | BindingFlags.Instance)!
					.SetValue(investigator, searchText.Object);

				// Act (tick 1 enters search mode, tick 2 advances progress)
				investigator.Update(this.context.LocalPlayerMock.Object);
				investigator.Update(this.context.LocalPlayerMock.Object);

				// Assert
				searchGo.Verify(g => g.SetActive(true), Times.AtLeastOnce);
				Assert.Equal("FindKillTime", this.context.PopUpBodyMock.Object.text);
			});
		}
		finally
		{
			MockTimeget_deltaTimeHelper.Instance = prevDelta!;
		}
	}

	[Fact]
	public void Investigator_RolePlayerKilledAction_UpgradesAssistant()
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

		// Assert
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, ExtremeRoleManager.GameRole[2].Core.Id);
	}

	[Fact]
	public void Investigator_AllReset_UpgradesAssistant()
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
		var (_, assistantInfo) = RoleTestContext.CreatePlayerMock(2, "Assistant", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, assistantInfo.Object);
		ExtremeRoleManager.GameRole[1] = investigator;
		ExtremeRoleManager.GameRole[2] = assistant;

		// Act
		investigator.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(ExtremeRoleId.InvestigatorApprentice, ExtremeRoleManager.GameRole[2].Core.Id);
	}

	private static Investigator createInitializedInvestigator(int controlId)
	{
		InvestigatorOfficeManager manager = new();
		manager.CreateRoleAllOption();
		Investigator investigator = Assert.IsType<Investigator>(manager.Roles[0]);
		investigator.SetControlId(controlId);
		investigator.Initialize();
		return investigator;
	}

	private static CrimeInfo createCrimeInfo(byte targetId, Vector2 pos)
	{
		return new CrimeInfo(
			targetId,
			3,
			pos,
			DateTime.UtcNow,
			ExtremeShipStatus.PlayerStatus.Killed,
			1.0f,
			ExtremeRoleType.Impostor,
			ExtremeRoleId.SpecialImpostor,
			RoleTypes.Impostor);
	}

	private static void withNoObstacles(Action action)
	{
		MockPhysicsHelpersAnyNonTriggersBetweenHelper? prevAnyNonTrig = MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance;
		MockConstantsget_ShipAndObjectsMaskHelper? prevShipMask = MockConstantsget_ShipAndObjectsMaskHelper.Instance;
		MockLayerMaskop_ImplicitHelper? prevLayerMask = MockLayerMaskop_ImplicitHelper.Instance;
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
			action();
		}
		finally
		{
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = prevAnyNonTrig!;
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = prevShipMask!;
			MockLayerMaskop_ImplicitHelper.Instance = prevLayerMask!;
		}
	}
}
