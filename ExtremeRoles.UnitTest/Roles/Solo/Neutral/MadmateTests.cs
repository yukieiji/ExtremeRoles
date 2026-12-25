using System;

using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Neutral.Madmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MadmateTests : IDisposable
{
	private readonly RoleTestContext context;

	public MadmateTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Madmate);
		MadmateRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<MadmateRole.MadmateOption, bool>(MadmateRole.MadmateOption.IsDontCountAliveCrew));
		Assert.False(role.Loader.GetValue<MadmateRole.MadmateOption, bool>(MadmateRole.MadmateOption.CanFixSabotage));
		Assert.False(role.Loader.GetValue<MadmateRole.MadmateOption, bool>(MadmateRole.MadmateOption.CanUseVent));
		Assert.False(role.Loader.GetValue<MadmateRole.MadmateOption, bool>(MadmateRole.MadmateOption.HasTask));
	}

	[Fact]
	public void ToFakeImpostor_SetsStatusIsFakeImpostorTrue()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		MadmateStatus status = Assert.IsType<MadmateStatus>(role.Status);
		Assert.False(status.IsFakeImpostor);

		// Act
		MadmateRole.ToFakeImpostor(1);

		// Assert
		Assert.True(status.IsFakeImpostor);
	}

	[Fact]
	public void Update_WhenHasTaskAndThresholdsZero_SeesImpostorAndSendsFakeImpostorRpc()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.HasTask, 1);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.SeeImpostorTaskGage, 0);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.CanSeeFromImpostor, 1);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.CanSeeFromImpostorTaskGage, 0);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		Color seeColor = role.GetTargetRoleSeeColor(new SpecialImpostor(), 2);

		// Assert
		Assert.Equal(Palette.ImpostorRed, seeColor);
		MadmateStatus status = Assert.IsType<MadmateStatus>(role.Status);
		Assert.True(status.IsFakeImpostor);
	}

	[Theory]
	[InlineData(GameOverReason.ImpostorsByVote, true)]
	[InlineData(GameOverReason.ImpostorsByKill, true)]
	[InlineData(GameOverReason.CrewmatesByTask, false)]
	public void ModifiedWinPlayer_AddsOnlyOnImpostorWinReasons(GameOverReason reason, bool expected)
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		WinnerContainer winners = new();

		// Act
		role.ModifiedWinPlayer(this.context.LocalPlayerInfoMock.Object, reason, in winners);

		// Assert
		Assert.Equal(expected, winners.Contains(this.context.LocalPlayerInfoMock.Object.PlayerName));
	}
}
