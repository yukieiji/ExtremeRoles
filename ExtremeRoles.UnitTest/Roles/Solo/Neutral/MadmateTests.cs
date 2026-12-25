using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Resources;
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
		this.context.AddCachedSprite(ObjectPath.SucideSprite);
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
	public void CreateAbility_IsAbilityUse_AndUseAbility_SendSelfKillRpc()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();
		this.context.ResetRpcBuffers();

		// Act
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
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
		MadmateRole.ToFakeImpostor(99);
		bool stillFalse = status.IsFakeImpostor;
		MadmateRole.ToFakeImpostor(1);

		// Assert
		Assert.False(stillFalse);
		Assert.True(status.IsFakeImpostor);
	}

	[Fact]
	public void Update_WhenTasksCrossThresholds_EnablesSeeImpostorAndSendsFakeImpostorRpc()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.HasTask, 1);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.SeeImpostorTaskGage, 5);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.CanSeeFromImpostor, 1);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.CanSeeFromImpostorTaskGage, 5);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(true);
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		Color seeColor = role.GetTargetRoleSeeColor(new SpecialImpostor(), 2);

		// Assert
		Assert.Equal(Palette.ImpostorRed, seeColor);
		MadmateStatus status = Assert.IsType<MadmateStatus>(role.Status);
		Assert.True(status.IsFakeImpostor);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void Update_WhenHasTaskFalse_DoesNothing()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		MadmateStatus status = Assert.IsType<MadmateStatus>(role.Status);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(status.IsFakeImpostor);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Theory]
	[InlineData(GameOverReason.ImpostorsByVote, true)]
	[InlineData(GameOverReason.ImpostorsByKill, true)]
	[InlineData(GameOverReason.ImpostorsBySabotage, true)]
	[InlineData(GameOverReason.ImpostorDisconnect, true)]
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
