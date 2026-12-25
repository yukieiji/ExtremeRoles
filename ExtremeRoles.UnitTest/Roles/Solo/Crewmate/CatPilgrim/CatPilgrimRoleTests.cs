using System;

using UnityEngine;
using Xunit;

using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate.CatPilgrim;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate.CatPilgrim;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CatPilgrimRoleTests : IDisposable
{
	private readonly RoleTestContext context;

	public CatPilgrimRoleTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.LocalRoleBehaviourMock.SetupGet(r => r.Blurb).Returns("Crewmate Intro Blurb");
			this.context.SetLobbyMode(false);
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
	public void CreateRoleAllOption_RegistersCategoryInCrewmateTab()
	{
		// Arrange
		var role = new CatPilgrimRole();

		// Act
		role.CreateRoleAllOption();

		// Assert
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.CatPilgrim);
		bool found = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(found);
		Assert.NotNull(category);
	}

	[Fact]
	public void Initialize_LoadsDefaultOptionValuesAndStartsUnawakened()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		var status = Assert.IsType<CatPilgrimStatusModel>(role.Status);
		Assert.Equal(0.5f, status.Config.AwakeTaskGage);
		Assert.Equal(0.7f, status.Config.AbilityAwakeTaskGage);
		Assert.Equal(10.0f, status.Config.ReviveDelayTime);
		Assert.Equal(10.0f, status.Config.ActiveTime);
		Assert.Equal(1.5f, status.Config.MoveSpeed);
		Assert.Equal(1, status.Config.MaxKillCount);
		Assert.Equal(0, status.Config.KillRange);
		Assert.False(status.Config.ReviveHasOtherVision);
		Assert.False(role.IsAwake);
		Assert.False(role.CanKill);
		Assert.False(role.IsAssignGhostRole);
		Assert.NotNull(role.AbilityClass);
	}

	[Fact]
	public void Initialize_WhenAwakeTaskGageZero_StartsAwake()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, CatPilgrimRole.Option.AwakeTaskGage, 0);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.IsAwake);
	}

	[Fact]
	public void GetColoredRoleName_WhenNotAwakeAndNotTruthColor_ReturnsCrewmate()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string name = role.GetColoredRoleName(false);

		// Assert
		Assert.Contains("Crewmate", name);
	}

	[Theory]
	[InlineData(true, false)]
	[InlineData(false, true)]
	[InlineData(true, true)]
	public void GetColoredRoleName_WhenAwakeOrTruthColor_ReturnsCatPilgrim(
		bool isTruthColor,
		bool isLobby)
	{
		// Arrange
		this.context.SetLobbyMode(isLobby);
		var role = new CatPilgrimRole();

		// Act
		string name = role.GetColoredRoleName(isTruthColor);

		// Assert
		Assert.Contains("CatPilgrim", name);
	}

	[Fact]
	public void GetNameColor_WhenNotAwakeAndNotTruthColor_ReturnsWhite()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		Color color = role.GetNameColor(false);

		// Assert
		Assert.Equal(Palette.White, color);
	}

	[Fact]
	public void GetNameColor_WhenTruthColor_ReturnsCatPilgrimCream()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();

		// Act
		Color color = role.GetNameColor(true);

		// Assert
		Assert.Equal(ColorPalette.CatPilgrimCream, color);
	}

	[Fact]
	public void GetFullDescription_WhenNotAwake_ReturnsCrewmateFullDescription()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("CrewmateFullDescription", description);
	}

	[Fact]
	public void GetFullDescription_WhenAwake_ReturnsCatPilgrimFullDescription()
	{
		// Arrange
		this.context.SetLobbyMode(true);
		var role = new CatPilgrimRole();

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("CatPilgrimFullDescription", description);
	}

	[Fact]
	public void GetImportantText_WhenNotAwake_ReturnsCrewImportantText()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("crewImportantText", text);
	}

	[Fact]
	public void GetIntroDescription_WhenNotAwake_ReturnsCrewmateBlurb()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string intro = role.GetIntroDescription();

		// Assert
		Assert.Contains("Crewmate Intro Blurb", intro);
	}

	[Fact]
	public void IsBlockShowMeetingRoleInfo_WhenWaitingToRevive_ReturnsTrue()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, CatPilgrimRole.Option.AbilityAwakeTaskGage, 0);
		role.Initialize();
		var status = (CatPilgrimStatusModel)role.Status!;
		status.StartWaitingToRevive();

		// Act
		bool meetingBlocked = role.IsBlockShowMeetingRoleInfo();

		// Assert
		Assert.True(meetingBlocked);
	}

	[Fact]
	public void IsBlockShowPlayingRoleInfo_WhenWaitingToRevive_ReturnsTrue()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, CatPilgrimRole.Option.AbilityAwakeTaskGage, 0);
		role.Initialize();
		var status = (CatPilgrimStatusModel)role.Status!;
		status.StartWaitingToRevive();

		// Act
		bool playingBlocked = role.IsBlockShowPlayingRoleInfo();

		// Assert
		Assert.True(playingBlocked);
	}
}
