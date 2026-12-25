using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SupporterTests : IDisposable
{
	private readonly RoleTestContext context;

	public SupporterTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void SupporterManager_CreateOption_RegistersExpectedRole()
	{
		// Arrange
		SupporterManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Supporter, manager.BaseRole.Core.Id);
	}

	[Fact]
	public void IntroBeginSetUp_CrewmateSupporter_PrioritizesMarlinOverRegularCrew()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		Supporter supporter = createInitializedSupporter();
		var (marlinPlayer, _) = RoleTestContext.CreatePlayerMock(2, "MarlinPlayer", Vector3.zero, false, false);
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(3, "CrewPlayer", Vector3.zero, false, false);
		Marlin marlin = new();
		SpecialCrew crew = new();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, marlinPlayer.Object, crewPlayer.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(marlinPlayer.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(crewPlayer.Object);
		ExtremeRoleManager.GameRole[1] = supporter;
		ExtremeRoleManager.GameRole[2] = marlin;
		ExtremeRoleManager.GameRole[3] = crew;

		// Act
		supporter.IntroBeginSetUp();
		string marlinTag = supporter.GetRolePlayerNameTag(marlin, 2);
		string crewTag = supporter.GetRolePlayerNameTag(crew, 3);
		Color marlinColor = supporter.GetTargetRoleSeeColor(marlin, 2);
		string fullDesc = supporter.GetFullDescription();
		string introDesc = supporter.GetIntroDescription();

		// Assert
		Assert.Contains("★", marlinTag);
		Assert.Equal(string.Empty, crewTag);
		Assert.Equal(marlin.GetNameColor(), marlinColor);
		Assert.Contains("MarlinPlayer", fullDesc);
		Assert.Contains("MarlinPlayer", introDesc);
	}

	[Fact]
	public void IntroBeginSetUp_CrewmateSupporter_FallsBackToCrewmateWhenNoMarlin()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		Supporter supporter = createInitializedSupporter();
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(3, "CrewOnly", Vector3.zero, false, false);
		var (impPlayer, _) = RoleTestContext.CreatePlayerMock(4, "Imp", Vector3.zero, false, false);
		SpecialCrew crew = new();
		SpecialImpostor imp = new();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, crewPlayer.Object, impPlayer.Object);
		ExtremeRoleManager.GameRole[1] = supporter;
		ExtremeRoleManager.GameRole[3] = crew;
		ExtremeRoleManager.GameRole[4] = imp;

		// Act
		supporter.IntroBeginSetUp();
		string crewTag = supporter.GetRolePlayerNameTag(crew, 3);
		string impTag = supporter.GetRolePlayerNameTag(imp, 4);

		// Assert
		Assert.Contains("★", crewTag);
		Assert.Equal(string.Empty, impTag);
	}

	[Fact]
	public void IntroBeginSetUp_ImpostorSupporter_PrioritizesAssassin()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		Supporter supporter = createInitializedSupporter();
		supporter.Core.Team = ExtremeRoles.Roles.API.ExtremeRoleType.Impostor;
		var (assassinPlayer, _) = RoleTestContext.CreatePlayerMock(2, "AssassinPlayer", Vector3.zero, false, false);
		var (impPlayer, _) = RoleTestContext.CreatePlayerMock(3, "ImpPlayer", Vector3.zero, false, false);
		Assassin assassin = new();
		SpecialImpostor imp = new();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, assassinPlayer.Object, impPlayer.Object);
		ExtremeRoleManager.GameRole[1] = supporter;
		ExtremeRoleManager.GameRole[2] = assassin;
		ExtremeRoleManager.GameRole[3] = imp;

		// Act
		supporter.IntroBeginSetUp();
		string assassinTag = supporter.GetRolePlayerNameTag(assassin, 2);
		string impTag = supporter.GetRolePlayerNameTag(imp, 3);
		string fullDesc = supporter.GetFullDescription();

		// Assert
		Assert.Contains("★", assassinTag);
		Assert.Equal(string.Empty, impTag);
		Assert.Contains("SupporterImposterFullDescription", fullDesc);
	}

	[Fact]
	public void IntroBeginSetUp_ImpostorSupporter_FallsBackToImpostorWhenNoAssassin()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		Supporter supporter = createInitializedSupporter();
		supporter.Core.Team = ExtremeRoles.Roles.API.ExtremeRoleType.Impostor;
		var (impPlayer, _) = RoleTestContext.CreatePlayerMock(2, "ImpOnly", Vector3.zero, false, false);
		var (crewPlayer, _) = RoleTestContext.CreatePlayerMock(3, "CrewPlayer", Vector3.zero, false, false);
		SpecialImpostor imp = new();
		SpecialCrew crew = new();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, impPlayer.Object, crewPlayer.Object);
		ExtremeRoleManager.GameRole[1] = supporter;
		ExtremeRoleManager.GameRole[2] = imp;
		ExtremeRoleManager.GameRole[3] = crew;

		// Act
		supporter.IntroBeginSetUp();
		string impTag = supporter.GetRolePlayerNameTag(imp, 2);
		string crewTag = supporter.GetRolePlayerNameTag(crew, 3);

		// Assert
		Assert.Contains("★", impTag);
		Assert.Equal(string.Empty, crewTag);
	}

	[Fact]
	public void IntroBeginSetUp_WhenNoValidTargets_KeepsTargetUnset()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		this.context.TranslationMock
			.Setup(t => t.GetString("SupporterIntroDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		Supporter supporter = createInitializedSupporter();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		ExtremeRoleManager.GameRole[1] = supporter;

		// Act
		supporter.IntroBeginSetUp();
		string tag = supporter.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.Equal(string.Empty, tag);
	}

	private static Supporter createInitializedSupporter()
	{
		SupporterManager manager = new();
		manager.CreateRoleAllOption();
		Supporter role = Assert.IsType<Supporter>(manager.BaseRole);
		role.Initialize();
		return role;
	}
}
