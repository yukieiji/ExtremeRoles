using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class UnderWarperTests : IDisposable
{
	private readonly RoleTestContext context;

	public UnderWarperTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.UnderWarper);
		UnderWarper role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<UnderWarper.UnderWarperOption, int>(UnderWarper.UnderWarperOption.AwakeKillCount));
		Assert.Equal(2, role.Loader.GetValue<UnderWarper.UnderWarperOption, int>(UnderWarper.UnderWarperOption.VentLinkKillCout));
		Assert.Equal(2, role.Loader.GetValue<UnderWarper.UnderWarperOption, int>(UnderWarper.UnderWarperOption.NoVentAnimeKillCout));
		Assert.False(role.Loader.GetValue<UnderWarper.UnderWarperOption, bool>(UnderWarper.UnderWarperOption.WallHackVent));
		Assert.Equal(2.75f, role.Loader.GetValue<UnderWarper.UnderWarperOption, float>(UnderWarper.UnderWarperOption.Range), 2);
	}

	[Fact]
	public void TryRolePlayerKillToAndResetOnMeetingEnd_AwakesAndUnlocksNoVentAnime()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		UnderWarper role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, UnderWarper.UnderWarperOption.VentLinkKillCout, 5);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool beforeAwake = role.IsAwake;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.False(beforeAwake);
		Assert.True(role.IsAwake);
		Assert.True(role.IsNoVentAnime);
		Assert.True(UnderWarper.IsNoAnimateVent);
		Assert.False(UnderWarper.IsWallHackVent);
	}

	[Fact]
	public void GetDisplayInfo_RespectsAwakeState()
	{
		// Arrange
		this.context.SetLobbyMode(false);
		UnderWarper role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string asleepName = role.GetColoredRoleName(false);
		Color asleepColor = role.GetNameColor(false);
		string truthName = role.GetColoredRoleName(true);

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
		Assert.Contains("UnderWarper", truthName);
	}
}
