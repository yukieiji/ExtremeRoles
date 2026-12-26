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
public sealed class SpecialDoveTests : IDisposable
{
	private readonly RoleTestContext context;

	public SpecialDoveTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void RoleSpecificInit_DefaultsUseVentToFalseAndReturnsSdTag()
	{
		// Arrange
		SpecialDove role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();
		string tag = role.GetRoleTag();

		// Assert
		Assert.Equal("Sd", tag);
		Assert.False(role.UseVent);
	}

	[Fact]
	public void RoleSpecificInit_AppliesCustomUseVentOption()
	{
		// Arrange
		SpecialDove role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, SpecialDove.SpecialDoveOption.UseVent, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.UseVent);
	}

	[Fact]
	public void Update_WhenTaskCompleted_SendsConfiguredTaskCompletedMoneyRpc()
	{
		// Arrange
		LiberalDefaultOptionLoader option = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<LiberalDefaultOptionLoader>();
		LiberalMoneyBankSystem bank = ExtremeSystemTypeManager.Instance.CreateOrGet(
			LiberalMoneyBankSystem.SystemType, () => new LiberalMoneyBankSystem(option));
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		SpecialDove role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, SpecialDove.SpecialDoveOption.TaskCompletedMoney, 9);
		role.Initialize();

		Mock<NetworkedPlayerInfo.TaskInfo> doneTask = new(IntPtr.Zero);
		doneTask.SetupGet(t => t.Id).Returns((uint)1);
		doneTask.SetupGet(t => t.Complete).Returns(true);
		Mock<NetworkedPlayerInfo.TaskInfo> pendingTask = new(IntPtr.Zero);
		pendingTask.SetupGet(t => t.Id).Returns((uint)2);
		pendingTask.SetupGet(t => t.Complete).Returns(false);
		this.context.LocalPlayerInfoMock.SetupGet(i => i.Tasks).Returns(
			RoleTestContext.CreateIl2CppListMock(doneTask.Object, pendingTask.Object).Object);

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
			Assert.Equal(10.0f, bank.Money, 3);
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
		SpecialDove role = new();
		role.CreateRoleAllOption();
		role.Initialize();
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
		SpecialDove role = new();
		role.CreateRoleAllOption();
		role.Initialize();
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
		SpecialDove role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (other, _) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);
		other.Setup(p => p.ClearTasks());

		// Act
		role.ExiledAction(other.Object);

		// Assert
		other.Verify(p => p.ClearTasks(), Times.Never);
	}
}
