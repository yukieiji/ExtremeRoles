using System;

using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class VanillaRoleWrapperTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockExtensionsToTextColorHelper? previousTextColorHelper;

	public VanillaRoleWrapperTests()
	{
		this.previousTextColorHelper = MockExtensionsToTextColorHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			Mock<MockExtensionsToTextColorHelper> textColor = new();
			textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
			MockExtensionsToTextColorHelper.Instance = textColor.Object;
			this.context.TranslationMock
				.Setup(t => t.GetString(StringNames.FakeTasks, It.IsAny<Il2CppReferenceArray<Il2CppSystem.Object>>()))
				.Returns("FakeTasks");
			this.context.TranslationMock
				.Setup(t => t.GetString(StringNames.FakeTasks, It.IsAny<Il2CppSystem.Object[]>()))
				.Returns("FakeTasks");
			this.context.TranslationMock
				.Setup(t => t.GetString(StringNames.ImpostorTask, It.IsAny<Il2CppReferenceArray<Il2CppSystem.Object>>()))
				.Returns("ImpostorTask");
			this.context.TranslationMock
				.Setup(t => t.GetString(StringNames.ImpostorTask, It.IsAny<Il2CppSystem.Object[]>()))
				.Returns("ImpostorTask");
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockExtensionsToTextColorHelper.Instance = this.previousTextColorHelper!;
		this.context.Dispose();
	}

	[Theory]
	[InlineData(RoleTypes.Crewmate, ExtremeRoleType.Crewmate, false, false)]
	[InlineData(RoleTypes.Engineer, ExtremeRoleType.Crewmate, false, true)]
	[InlineData(RoleTypes.Impostor, ExtremeRoleType.Impostor, true, true)]
	public void Constructor_SetsTeamKillAndVentProperties(
		RoleTypes vanillaId,
		ExtremeRoleType expectedTeam,
		bool expectedCanKill,
		bool expectedUseVent)
	{
		// Arrange
		Color expectedColor = expectedTeam == ExtremeRoleType.Impostor ? Palette.ImpostorRed : Palette.White;

		// Act
		VanillaRoleWrapper role = new(vanillaId);

		// Assert
		Assert.Equal(ExtremeRoleId.VanillaRole, role.Core.Id);
		Assert.Equal(vanillaId, role.VanilaRoleId);
		Assert.Equal(expectedTeam, role.Core.Team);
		Assert.Equal(expectedCanKill, role.CanKill);
		Assert.Equal(expectedUseVent, role.UseVent);
		Assert.Equal(expectedColor, role.Core.Color);
	}

	[Fact]
	public void SetAnotherRole_WhenSameVanillaRole_ClearsAnotherRole()
	{
		// Arrange
		VanillaRoleWrapper crew = new(RoleTypes.Crewmate)
		{
			CanHasAnotherRole = true,
		};
		VanillaRoleWrapper sameCrew = new(RoleTypes.Crewmate);

		// Act
		crew.SetAnotherRole(sameCrew);

		// Assert
		Assert.Null(crew.AnotherRole);
		Assert.False(crew.CanHasAnotherRole);
	}

	[Fact]
	public void SetAnotherRole_WhenDifferentRole_CopiesPermissions()
	{
		// Arrange
		VanillaRoleWrapper crew = new(RoleTypes.Crewmate)
		{
			CanHasAnotherRole = true,
		};
		SpecialCrew other = new()
		{
			CanCallMeeting = false,
			CanUseAdmin = true,
			CanUseSecurity = true,
			CanUseVital = true,
		};

		// Act
		crew.SetAnotherRole(other);

		// Assert
		Assert.False(crew.CanCallMeeting);
		Assert.True(crew.CanUseAdmin);
		Assert.True(crew.CanUseSecurity);
		Assert.True(crew.CanUseVital);
	}

	[Fact]
	public void GetFullDescription_ReturnsVanillaKey()
	{
		// Arrange
		VanillaRoleWrapper crew = new(RoleTypes.Crewmate);

		// Act
		string description = crew.GetFullDescription();

		// Assert
		Assert.Equal("CrewmateFullDescription", description);
	}

	[Fact]
	public void DisplayInfo_WhenAnotherRoleIsAsleep_MatchesSoloCrewmate()
	{
		// Arrange
		VanillaRoleWrapper solo = new(RoleTypes.Crewmate);
		string expectedName = solo.GetColoredRoleName(false);
		string expectedIntro = solo.GetIntroDescription();
		string expectedImportant = solo.GetImportantText(true);

		this.context.SetLobbyMode(false);
		VanillaRoleWrapper crewAsleep = new(RoleTypes.Crewmate)
		{
			CanHasAnotherRole = true,
		};
		Survivor asleep = new();
		asleep.CreateRoleAllOption();
		asleep.Initialize();
		crewAsleep.SetAnotherRole(asleep);

		// Act
		string asleepName = crewAsleep.GetColoredRoleName(false);
		string asleepIntro = crewAsleep.GetIntroDescription();
		string asleepImportant = crewAsleep.GetImportantText(true);

		// Assert
		Assert.Equal(expectedName, asleepName);
		Assert.Equal(expectedIntro, asleepIntro);
		Assert.DoesNotContain("introAnd", asleepIntro);
		Assert.Equal(expectedImportant, asleepImportant);
	}

	[Fact]
	public void GetIntroDescription_WhenMultiAssignAwake_ContainsIntroAnd()
	{
		// Arrange
		VanillaRoleWrapper crew = new(RoleTypes.Crewmate)
		{
			CanHasAnotherRole = true,
		};
		SpecialCrew other = new();
		crew.SetAnotherRole(other);

		// Act
		string intro = crew.GetIntroDescription();

		// Assert
		Assert.Contains("introAnd", intro);
	}

	[Fact]
	public void GetImportantText_WhenImpostor_ContainsImpostorTaskAndFakeTasks()
	{
		// Arrange
		VanillaRoleWrapper imp = new(RoleTypes.Impostor);

		// Act
		string important = imp.GetImportantText(true);

		// Assert
		Assert.Contains("ImpostorTask", important);
		Assert.Contains("FakeTasks", important);
	}

	[Fact]
	public void GetImportantText_WhenMultiAssignWithoutTask_AppendsFakeTasks()
	{
		// Arrange
		VanillaRoleWrapper crew = new(RoleTypes.Crewmate)
		{
			CanHasAnotherRole = true,
		};
		SpecialCrew other = new()
		{
			HasTask = false,
		};
		crew.SetAnotherRole(other);

		// Act
		string important = crew.GetImportantText(true);

		// Assert
		Assert.Contains("FakeTasks", important);
	}

	[Fact]
	public void GetImportantText_WhenMultiAssignWithFakeTaskDisabled_OmitsFakeTasks()
	{
		// Arrange
		VanillaRoleWrapper crew = new(RoleTypes.Crewmate)
		{
			CanHasAnotherRole = true,
		};
		SpecialCrew other = new()
		{
			HasTask = false,
		};
		crew.SetAnotherRole(other);

		// Act
		string important = crew.GetImportantText(false);

		// Assert
		Assert.DoesNotContain("FakeTasks", important);
	}
}
