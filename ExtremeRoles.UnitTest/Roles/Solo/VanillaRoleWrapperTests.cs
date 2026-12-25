using System;

using AmongUs.GameOptions;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class VanillaRoleWrapperTests : IDisposable
{
	private readonly RoleTestContext context;

	public VanillaRoleWrapperTests()
	{
		this.context = new RoleTestContext();
		ExtremeGameModeManager.Create(GameModes.Normal);
	}

	public void Dispose()
	{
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
		// Arrange & Act
		VanillaRoleWrapper role = new(vanillaId);

		// Assert
		Assert.Equal(ExtremeRoleId.VanillaRole, role.Core.Id);
		Assert.Equal(vanillaId, role.VanilaRoleId);
		Assert.Equal(expectedTeam, role.Core.Team);
		Assert.Equal(expectedCanKill, role.CanKill);
		Assert.Equal(expectedUseVent, role.UseVent);
	}

	[Fact]
	public void OverrideAnotherRoleSetting_AndDisplayInfo_CoverCrewImpostorAndMultiAssignBranches()
	{
		// Arrange
		var prevTextColor = MockExtensionsToTextColorHelper.Instance;
		Moq.Mock<MockExtensionsToTextColorHelper> textColor = new();
		textColor.Setup(h => h.Invoke(Moq.It.IsAny<UnityEngine.Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper.Instance = textColor.Object;
		this.context.TranslationMock
			.Setup(t => t.GetString(StringNames.FakeTasks, Moq.It.IsAny<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>>()))
			.Returns("FakeTasks");
		this.context.TranslationMock
			.Setup(t => t.GetString(StringNames.FakeTasks, Moq.It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("FakeTasks");
		try
		{
			VanillaRoleWrapper crew = new(RoleTypes.Crewmate);
			VanillaRoleWrapper sameCrew = new(RoleTypes.Crewmate);
			VanillaRoleWrapper imp = new(RoleTypes.Impostor);

			// Act - same vanilla role clears AnotherRole inside SetAnotherRole -> OverrideAnotherRoleSetting
			crew.CanHasAnotherRole = true;
			crew.SetAnotherRole(sameCrew);
			bool clearedWhenSame = crew.AnotherRole is null && !crew.CanHasAnotherRole;

			// Act - different role copies permissions
			VanillaRoleWrapper crew2 = new(RoleTypes.Crewmate)
			{
				CanHasAnotherRole = true,
			};
			ExtremeRoles.Roles.Solo.Crewmate.SpecialCrew other = new()
			{
				CanCallMeeting = false,
				CanUseAdmin = true,
				CanUseSecurity = true,
				CanUseVital = true,
			};
			crew2.SetAnotherRole(other);

			// Act - display strings (solo crew, solo imp, multi-assign crew, multi-assign with asleep role)
			string crewFull = crew.GetFullDescription();
			string crewName = crew.GetColoredRoleName(false);
			string crewIntro = crew.GetIntroDescription();
			string crewImp = crew.GetImportantText(true);
			string impIntro = imp.GetIntroDescription();
			string impImportant = imp.GetImportantText(true);
			string multiIntro = crew2.GetIntroDescription();
			string multiImportant = crew2.GetImportantText(true);
			other.HasTask = false;
			string multiFakeTask = crew2.GetImportantText(true);

			// Act - asleep another role behaves like solo
			this.context.SetLobbyMode(false);
			VanillaRoleWrapper crewAsleep = new(RoleTypes.Crewmate)
			{
				CanHasAnotherRole = true,
			};
			ExtremeRoles.Roles.Solo.Crewmate.Survivor asleep = new();
			asleep.CreateRoleAllOption();
			asleep.Initialize();
			crewAsleep.SetAnotherRole(asleep);
			string asleepName = crewAsleep.GetColoredRoleName(false);
			string asleepIntro = crewAsleep.GetIntroDescription();
			string asleepImportant = crewAsleep.GetImportantText(true);

			// Assert
			Assert.True(clearedWhenSame);
			Assert.False(crew2.CanCallMeeting);
			Assert.True(crew2.CanUseAdmin);
			Assert.True(crew2.CanUseSecurity);
			Assert.True(crew2.CanUseVital);
			Assert.Contains("CrewmateFullDescription", crewFull);
			Assert.NotEmpty(crewName);
			Assert.NotEmpty(crewIntro);
			Assert.NotEmpty(crewImp);
			Assert.NotEmpty(impIntro);
			Assert.NotEmpty(impImportant);
			Assert.Contains("introAnd", multiIntro);
			Assert.Contains("FakeTasks", multiFakeTask);
			Assert.NotEmpty(multiImportant);
			Assert.NotEmpty(asleepName);
			Assert.NotEmpty(asleepIntro);
			Assert.NotEmpty(asleepImportant);
		}
		finally
		{
			MockExtensionsToTextColorHelper.Instance = prevTextColor!;
		}
	}
}
