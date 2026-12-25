using System;

using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HereticTests : IDisposable
{
	private readonly RoleTestContext context;

	public HereticTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Heretic);
		Heretic role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Heretic.Option, bool>(Heretic.Option.UseVent));
		Assert.False(role.Loader.GetValue<Heretic.Option, bool>(Heretic.Option.HasTask));
		Assert.False(role.Loader.GetValue<Heretic.Option, bool>(Heretic.Option.CanKillImpostor));
	}

	[Theory]
	[InlineData(GameOverReason.ImpostorsByVote, true)]
	[InlineData(GameOverReason.ImpostorsByKill, true)]
	[InlineData(GameOverReason.ImpostorsBySabotage, true)]
	[InlineData(GameOverReason.CrewmatesByTask, false)]
	public void ModifiedWinPlayer_AddsHereticOnlyOnImpostorWinReasons(GameOverReason reason, bool expectedAdded)
	{
		// Arrange
		Heretic role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		WinnerContainer winners = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, reason, in winners);

		// Assert
		Assert.Equal(expectedAdded, winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}

	[Fact]
	public void IsSameTeam_WhenCannotKillImpostor_TreatsImpostorAsSameTeam()
	{
		// Arrange
		Heretic role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		SpecialImpostor imp = new();

		// Act
		bool sameTeam = role.IsSameTeam(imp);

		// Assert
		Assert.True(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WhenCanKillImpostor_TreatsImpostorAsDifferentTeam()
	{
		// Arrange
		Heretic role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Heretic.Option.CanKillImpostor, 1);
		role.Initialize();
		SpecialImpostor imp = new();

		// Act
		bool sameTeam = role.IsSameTeam(imp);

		// Assert
		Assert.False(sameTeam);
	}
}
