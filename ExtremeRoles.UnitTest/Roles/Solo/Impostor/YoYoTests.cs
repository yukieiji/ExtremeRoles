using System;
using System.Collections.Generic;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class YoYoTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];
	private readonly List<float> rpcFloats = [];

	public YoYoTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.YoYo);
			this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(10f, 20f));
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			rpcWriter.Setup(w => w.Write(It.IsAny<float>())).Callback((float f) => this.rpcFloats.Add(f));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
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
	public void Initialize_RegistersRoleAndImpostorTeam()
	{
		// Arrange
		YoYo role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.Equal(ExtremeRoleId.YoYo, role.Core.Id);
		Assert.True(role.IsImpostor());
		Assert.Null(role.SavedPosition);
	}

	[Fact]
	public void SetMark_UpdatesSavedPositionAndButtonText()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: true);
		role.CreateAbility();
		Vector2 markPos = new(5f, -15f);

		// Act
		role.SetMark(markPos, isCreateMarker: false);

		// Assert
		Assert.NotNull(role.SavedPosition);
		Assert.Equal(markPos, role.SavedPosition!.Value);
		Assert.Equal("YoYoTeleportLocation", role.Button!.Behavior.Graphic.Text);
	}

	[Fact]
	public void SetMark_WhenCalledAgain_OverwritesPreviousPosition()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: true);
		role.SetMark(new Vector2(1f, 2f), isCreateMarker: false);

		// Act
		role.SetMark(new Vector2(3f, 4f), isCreateMarker: false);

		// Assert
		Assert.Equal(new Vector2(3f, 4f), role.SavedPosition!.Value);
	}

	[Fact]
	public void ClearMark_ClearsSavedPositionAndRestoresButtonText()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: true);
		role.CreateAbility();
		role.SetMark(new Vector2(5f, -15f), isCreateMarker: false);

		// Act
		role.ClearMark();

		// Assert
		Assert.Null(role.SavedPosition);
		Assert.Equal("YoYoSaveLocation", role.Button!.Behavior.Graphic.Text);
	}

	[Fact]
	public void UseAbilityInternal_WhenNoMarkSaved_SavesCurrentPosition()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: true);
		this.rpcCommands.Clear();

		// Act
		bool result = role.UseAbilityInternal(isCreateMarker: false);

		// Assert
		Assert.True(result);
		Assert.Equal(new Vector2(10f, 20f), role.SavedPosition!.Value);
		Assert.Empty(this.rpcCommands);
	}

	[Fact]
	public void UseAbilityInternal_WhenMarkSaved_TeleportsWithSnapRpcAndClearsMark()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: true);
		Mock<CustomNetworkTransform> netTransform = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(netTransform.Object);
		role.SetMark(new Vector2(5f, -15f), isCreateMarker: false);
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.rpcFloats.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.UseAbilityInternal(isCreateMarker: false);

		// Assert
		Assert.True(result);
		Assert.Null(role.SavedPosition);
		Assert.Equal([(byte)RPCOperator.Command.UncheckedSnapTo], this.rpcCommands);
		Assert.Equal([(byte)1], this.rpcBytes);
		Assert.Equal([5f, -15f], this.rpcFloats);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenOptionEnabled_ClearsSavedPosition()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: true);
		role.SetMark(new Vector2(12f, 34f), isCreateMarker: false);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Null(role.SavedPosition);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenOptionDisabled_PreservesSavedPosition()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: false);
		role.SetMark(new Vector2(12f, 34f), isCreateMarker: false);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(new Vector2(12f, 34f), role.SavedPosition!.Value);
	}

	[Fact]
	public void CreateAbility_InitializesButtonAndAllowsUse()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: true);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(role.IsAbilityUse());
	}

	[Fact]
	public void RoleAbilityInit_WhenButtonMissing_LeavesButtonNull()
	{
		// Arrange
		YoYo role = createInitializedYoYo(resetOnMeeting: true);

		// Act
		role.RoleAbilityInit();

		// Assert
		Assert.Null(role.Button);
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenIsReduceAbilityCountFalse_DoesNotReduceCount()
	{
		// Arrange
		bool abilityExecuted = false;
		YoYo.YoYoAbilityBehavior behavior = new(
			"Test",
			null!,
			() => true,
			() =>
			{
				abilityExecuted = true;
				return true;
			});
		behavior.SetAbilityCount(3);
		behavior.IsReduceAbilityCount = false;

		// Act
		bool result = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.True(result);
		Assert.True(abilityExecuted);
		Assert.Equal(3, behavior.AbilityCount);
		Assert.Equal(AbilityState.CoolDown, newState);
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenIsReduceAbilityCountTrue_ReducesCount()
	{
		// Arrange
		bool abilityExecuted = false;
		YoYo.YoYoAbilityBehavior behavior = new(
			"Test",
			null!,
			() => true,
			() =>
			{
				abilityExecuted = true;
				return true;
			});
		behavior.SetAbilityCount(3);
		behavior.IsReduceAbilityCount = true;

		// Act
		bool result = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.True(result);
		Assert.True(abilityExecuted);
		Assert.Equal(2, behavior.AbilityCount);
		Assert.False(behavior.IsReduceAbilityCount);
		Assert.Equal(AbilityState.CoolDown, newState);
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenTimerPositive_ReturnsFalse()
	{
		// Arrange
		YoYo.YoYoAbilityBehavior behavior = new("YoYo", null!, () => true, () => true);
		behavior.SetAbilityCount(1);

		// Act
		bool result = behavior.TryUseAbility(1f, AbilityState.Ready, out AbilityState nextState);

		// Assert
		Assert.False(result);
		Assert.Equal(AbilityState.Ready, nextState);
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenNotReady_ReturnsFalse()
	{
		// Arrange
		YoYo.YoYoAbilityBehavior behavior = new("YoYo", null!, () => true, () => true);
		behavior.SetAbilityCount(1);

		// Act
		bool result = behavior.TryUseAbility(0f, AbilityState.CoolDown, out AbilityState nextState);

		// Assert
		Assert.False(result);
		Assert.Equal(AbilityState.CoolDown, nextState);
	}

	[Fact]
	public void Behavior_TryUseAbility_WhenAbilityReturnsFalse_ReturnsFalseAndPreservesCount()
	{
		// Arrange
		YoYo.YoYoAbilityBehavior behavior = new("YoYo", null!, () => true, () => false);
		behavior.SetAbilityCount(1);
		behavior.IsReduceAbilityCount = true;

		// Act
		bool result = behavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState nextState);

		// Assert
		Assert.False(result);
		Assert.Equal(1, behavior.AbilityCount);
		Assert.Equal(AbilityState.Ready, nextState);
	}

	[Fact]
	public void Behavior_Update_AfterSetAbilityCountPositive_ReturnsCoolDownThenCurrentState()
	{
		// Arrange
		YoYo.YoYoAbilityBehavior behavior = new("Test", null!, () => true, () => true);
		behavior.SetAbilityCount(1);

		// Act
		AbilityState first = behavior.Update(AbilityState.Ready);
		AbilityState second = behavior.Update(AbilityState.Ready);

		// Assert
		Assert.Equal(AbilityState.CoolDown, first);
		Assert.Equal(AbilityState.Ready, second);
	}

	[Fact]
	public void Behavior_Update_WhenCountZero_ReturnsNoneAfterFlagConsumed()
	{
		// Arrange
		YoYo.YoYoAbilityBehavior behavior = new("Test", null!, () => true, () => true);
		behavior.SetAbilityCount(0);
		behavior.Update(AbilityState.Ready);

		// Act
		AbilityState state = behavior.Update(AbilityState.Ready);

		// Assert
		Assert.Equal(AbilityState.None, state);
	}

	[Fact]
	public void Behavior_IsUse_ReflectsRemainingAbilityCount()
	{
		// Arrange
		YoYo.YoYoAbilityBehavior behavior = new("YoYo", null!, () => true, () => true);
		behavior.SetAbilityCount(1);
		bool canUseWithCount = behavior.IsUse();
		behavior.SetAbilityCount(0);

		// Act
		bool canUseZero = behavior.IsUse();

		// Assert
		Assert.True(canUseWithCount);
		Assert.False(canUseZero);
	}

	private YoYo createInitializedYoYo(bool resetOnMeeting)
	{
		YoYo role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, YoYo.YoYoOption.IsResetMarkOnMeeting, resetOnMeeting ? 1 : 0);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		return role;
	}
}
