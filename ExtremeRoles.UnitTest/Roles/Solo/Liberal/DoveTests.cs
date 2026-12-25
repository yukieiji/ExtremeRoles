using System;

using Microsoft.Extensions.DependencyInjection;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class DoveTests : IDisposable
{
	private readonly RoleTestContext context;

	public DoveTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void GetRoleTag_ReturnsDo()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		Dove role = new(new DoveCommonAbilityHandler(option), option);

		// Act
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Do", tag);
	}

	[Fact]
	public void Constructor_OverridesDefaultLiberalSettings()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.UseVent, 1);
		this.context.SetOptionSelection(option, LiberalGlobalSetting.LiberalVison, 10);

		// Act
		Dove role = new(new DoveCommonAbilityHandler(option), option);

		// Assert
		Assert.False(role.IsApplyEnvironmentVision);
		Assert.True(role.UseVent);
		Assert.Equal(option.GetValue<LiberalGlobalSetting, float>(LiberalGlobalSetting.LiberalVison), role.Vision, 3);
	}

	[Fact]
	public void Update_WhenTaskCompleted_SendsAddMoneyRpcWithConfiguredAmount()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		this.context.SetOptionSelection(option, LiberalGlobalSetting.TaskCompletedMoney, 7);
		LiberalMoneyBankSystem bank = ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		Mock<NetworkedPlayerInfo.TaskInfo> doneTask = new(IntPtr.Zero);
		doneTask.SetupGet(t => t.Id).Returns((uint)1);
		doneTask.SetupGet(t => t.Complete).Returns(true);
		Mock<NetworkedPlayerInfo.TaskInfo> pendingTask = new(IntPtr.Zero);
		pendingTask.SetupGet(t => t.Id).Returns((uint)2);
		pendingTask.SetupGet(t => t.Complete).Returns(false);
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(
			RoleTestContext.CreateIl2CppListMock(doneTask.Object, pendingTask.Object).Object);

		Dove role = new(new DoveCommonAbilityHandler(option), option);
		role.CreateRoleAllOption();
		role.Initialize();

		var previousDelta = MockTimeget_deltaTimeHelper.Instance;
		Mock<MockTimeget_deltaTimeHelper> delta = new();
		delta.Setup(h => h.Invoke()).Returns(0.5f);
		MockTimeget_deltaTimeHelper.Instance = delta.Object;
		try
		{
			this.context.ResetRpcBuffers();

			// Act
			role.Update(this.context.LocalPlayerMock.Object);
			role.Update(this.context.LocalPlayerMock.Object);

			// Assert
			Assert.Equal(8.0f, bank.Money, 3);
			Assert.Equal((byte)LiberalMoneyBankSystem.SystemType, this.context.LastSentSystemBytes[0]);
			Assert.Equal((byte)LiberalMoneyBankSystem.Ops.Add, this.context.LastSentSystemBytes[1]);
			Assert.Equal((byte)1, this.context.LastSentSystemBytes[2]);
			Assert.Equal((byte)LiberalMoneyHistory.Reason.AddOnTask, this.context.LastSentSystemBytes[3]);
		}
		finally
		{
			MockTimeget_deltaTimeHelper.Instance = previousDelta!;
		}
	}

	[Fact]
	public void ExiledAction_WhenLocalPlayer_ClearsTasks()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		Dove role = new(new DoveCommonAbilityHandler(option), option);
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Once);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenLocalPlayer_ClearsTasks()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		Dove role = new(new DoveCommonAbilityHandler(option), option);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);
		this.context.LocalPlayerMock.Setup(p => p.ClearTasks());

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		this.context.LocalPlayerMock.Verify(p => p.ClearTasks(), Times.Once);
	}

	[Fact]
	public void ExiledAction_WhenOtherPlayer_DoesNotClearTasks()
	{
		// Arrange
		LiberalDefaultOptionLoader option = getLiberalOption();
		Dove role = new(new DoveCommonAbilityHandler(option), option);
		var (other, _) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		other.Setup(p => p.ClearTasks());

		// Act
		role.ExiledAction(other.Object);

		// Assert
		other.Verify(p => p.ClearTasks(), Times.Never);
	}

	private static LiberalDefaultOptionLoader getLiberalOption()
	{
		return ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
	}
}
