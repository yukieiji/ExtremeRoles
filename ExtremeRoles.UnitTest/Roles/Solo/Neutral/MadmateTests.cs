using System;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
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
		try
		{
			this.context.AddCachedSprite(ObjectPath.SucideSprite);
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
	public void IsAbilityUse_WhenInitialized_ReturnsTrue()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_SendsUncheckedMurderPlayerRpcToSelf()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1, (byte)1, byte.MaxValue], this.context.WrittenBytes);
	}

	[Fact]
	public void ToFakeImpostor_WhenPlayerIdNotMadmate_DoesNotChangeStatus()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		MadmateStatus status = (MadmateStatus)role.Status!;

		// Act
		MadmateRole.ToFakeImpostor(99);

		// Assert
		Assert.False(status.IsFakeImpostor);
	}

	[Fact]
	public void ToFakeImpostor_WhenPlayerIdIsMadmate_SetsIsFakeImpostorTrue()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		MadmateStatus status = (MadmateStatus)role.Status!;

		// Act
		MadmateRole.ToFakeImpostor(1);

		// Assert
		Assert.True(status.IsFakeImpostor);
	}

	[Fact]
	public void Update_WhenTaskGageReachesThresholds_SetsFakeImpostorAndSendsRpc()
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
		this.context.LocalPlayerInfoMock
			.SetupGet(i => i.Tasks)
			.Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		MadmateStatus status = Assert.IsType<MadmateStatus>(role.Status);
		Assert.True(status.IsFakeImpostor);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.MadmateToFakeImpostor,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)1], this.context.WrittenBytes);
	}

	[Fact]
	public void Update_WhenTaskGageReachesSeeImpostorThreshold_EnablesSeeingImpostor()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.HasTask, 1);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.SeeImpostorTaskGage, 5);
		role.Initialize();
		Mock<NetworkedPlayerInfo.TaskInfo> task = new(IntPtr.Zero);
		task.SetupGet(t => t.Complete).Returns(true);
		this.context.LocalPlayerInfoMock
			.SetupGet(i => i.Tasks)
			.Returns(RoleTestContext.CreateIl2CppListMock(task.Object).Object);
		role.Update(this.context.LocalPlayerMock.Object);

		// Act
		Color seeColor = role.GetTargetRoleSeeColor(new SpecialImpostor(), 2);

		// Assert
		Assert.Equal(Palette.ImpostorRed, seeColor);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenSeeImpostorTaskGageZero_ReturnsImpostorRedImmediately()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.HasTask, 1);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.SeeImpostorTaskGage, 0);
		role.Initialize();

		// Act
		Color seeColor = role.GetTargetRoleSeeColor(new SpecialImpostor(), 2);

		// Assert
		Assert.Equal(Palette.ImpostorRed, seeColor);
	}

	[Fact]
	public void Initialize_WhenCanSeeFromImpostorAndTaskGageZero_SetsIsFakeImpostorTrue()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.HasTask, 1);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.CanSeeFromImpostor, 1);
		this.context.SetOptionSelection(role.Loader, MadmateRole.MadmateOption.CanSeeFromImpostorTaskGage, 0);

		// Act
		role.Initialize();

		// Assert
		MadmateStatus status = Assert.IsType<MadmateStatus>(role.Status);
		Assert.True(status.IsFakeImpostor);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenTargetHasFakeImpostorStatus_ReturnsImpostorRed()
	{
		// Arrange
		MadmateRole observer = new();
		observer.CreateRoleAllOption();
		this.context.SetOptionSelection(observer.Loader, MadmateRole.MadmateOption.HasTask, 1);
		this.context.SetOptionSelection(observer.Loader, MadmateRole.MadmateOption.SeeImpostorTaskGage, 0);
		observer.Initialize();

		MadmateRole target = new();
		target.CreateRoleAllOption();
		target.Initialize();
		ExtremeRoleManager.GameRole[2] = target;
		MadmateRole.ToFakeImpostor(2);

		// Act
		Color seeColor = observer.GetTargetRoleSeeColor(target, 2);

		// Assert
		Assert.Equal(Palette.ImpostorRed, seeColor);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenTargetIsCrewmate_ReturnsWhite()
	{
		// Arrange
		MadmateRole observer = new();
		observer.CreateRoleAllOption();
		this.context.SetOptionSelection(observer.Loader, MadmateRole.MadmateOption.HasTask, 1);
		this.context.SetOptionSelection(observer.Loader, MadmateRole.MadmateOption.SeeImpostorTaskGage, 0);
		observer.Initialize();

		// Act
		Color seeColor = observer.GetTargetRoleSeeColor(new SpecialCrew(), 2);

		// Assert
		Assert.Equal(Palette.White, seeColor);
	}

	[Fact]
	public void Update_WhenHasTaskFalse_DoesNothing()
	{
		// Arrange
		MadmateRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		MadmateStatus status = (MadmateStatus)role.Status!;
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
	[InlineData(GameOverReason.HideAndSeek_ImpostorsByKills, true)]
	[InlineData((GameOverReason)RoleGameOverReason.AssassinationMarin, true)]
	[InlineData((GameOverReason)RoleGameOverReason.TeroristoTeroWithShip, true)]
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
