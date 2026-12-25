using System;

using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Neutral.IronMate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class IronMateTests : IDisposable
{
	private readonly RoleTestContext context;

	public IronMateTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.IronMate);
		IronMateRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<IronMateRole.Option, int>(IronMateRole.Option.BlockNum));
		Assert.False(role.IsAwake);
	}

	[Fact]
	public void RoleSpecificInit_InitializesStatusSystemAndAbilityHandler()
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.IsType<IronMateStatusModel>(role.Status);
		Assert.IsType<IronMateAbilityHandler>(role.AbilityClass);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<IronMateGurdSystem>(ExtremeSystemType.IronMateGuard, out _));
	}

	[Theory]
	[InlineData(GameOverReason.CrewmatesByVote, true)]
	[InlineData(GameOverReason.CrewmatesByTask, true)]
	[InlineData(GameOverReason.CrewmateDisconnect, true)]
	[InlineData(GameOverReason.ImpostorsByKill, false)]
	public void ModifiedWinPlayer_AddsOnlyOnCrewmateWinReasons(GameOverReason reason, bool expected)
	{
		// Arrange
		IronMateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		WinnerContainer winners = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, reason, in winners);

		// Assert
		Assert.Equal(expected, winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void GetDisplayInfo_DisguisesAsCrewmateUnlessTruthColor()
	{
		// Arrange
		IronMateRole role = new();

		// Act
		string disguised = role.GetColoredRoleName(false);
		string truth = role.GetColoredRoleName(true);
		Color disguisedColor = role.GetNameColor(false);

		// Assert
		Assert.Contains("Crewmate", disguised);
		Assert.Contains("IronMate", truth);
		Assert.Equal(Palette.White, disguisedColor);
	}
}
