using System;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AcceleratorTests : IDisposable
{
	private readonly RoleTestContext context;

	public AcceleratorTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Accelerator);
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
	public void AcceleratorManager_CreateOption_RegistersExpectedRoleAndOptions()
	{
		// Arrange
		AcceleratorManager manager = new();

		// Act
		manager.CreateRoleAllOption();
		ExtremeRoleId roleId = manager.BaseRole.Core.Id;
		float speed = manager.Loader.GetValue<AcceleratorRole.Option, float>(AcceleratorRole.Option.Speed);
		bool useOtherPlayer = manager.Loader.GetValue<AcceleratorRole.Option, bool>(AcceleratorRole.Option.UseOtherPlayer);

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Accelerator, roleId);
		Assert.Equal(1.0f, speed, 3);
		Assert.True(useOtherPlayer);
	}

	[Fact]
	public void RoleSpecificInit_InitializesAcceleratorStatusWithButtonsEnabled()
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.5f, true);

		// Act
		AcceleratorStatus? status = role.Status as AcceleratorStatus;

		// Assert
		Assert.NotNull(status);
		Assert.True(status.EnableUseButton);
		Assert.True(status.EnableVentButton);
	}

	[Fact]
	public void CreateAbility_CreatesReclickableCountButtonWithCrewmateLabel()
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.5f, true);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		ReclickCountBehavior behavior = Assert.IsType<ReclickCountBehavior>(role.Button.Behavior);
		Assert.Equal(3, behavior.AbilityCount);
	}

	[Theory]
	[InlineData(false, false)]
	[InlineData(true, true)]
	public void IsAbilityActive_ReflectsLocalPlayerMoveableState(bool moveable, bool expected)
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.0f, true);
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(moveable);

		// Act
		bool result = role.IsAbilityActive();

		// Assert
		Assert.Equal(expected, result);
	}

	[Fact]
	public void Ability_WhenTargetPlayerNotRegistered_ReturnsWithoutChangingStatus()
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.0f, true);
		ExtremeRoleManager.GameRole[this.context.LocalPlayerMock.Object.PlayerId] = role;
		MessageReader reader = createReader(AcceleratorRole.AcceleratorRpc.Setup, 99, 1.0f, 2.0f);

		// Act
		AcceleratorRole.Ability(ref reader);

		// Assert
		AcceleratorStatus status = Assert.IsType<AcceleratorStatus>(role.Status);
		Assert.True(status.EnableUseButton);
		Assert.True(status.EnableVentButton);
	}

	[Fact]
	public void Ability_WhenRoleMismatch_ReturnsWithoutChangingStatus()
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.0f, true);
		MessageReader reader = createReader(
			AcceleratorRole.AcceleratorRpc.Setup,
			this.context.LocalPlayerMock.Object.PlayerId,
			1.0f,
			2.0f);

		// Act
		AcceleratorRole.Ability(ref reader);

		// Assert
		AcceleratorStatus status = Assert.IsType<AcceleratorStatus>(role.Status);
		Assert.True(status.EnableUseButton);
		Assert.True(status.EnableVentButton);
	}

	[Fact]
	public void CleanUp_WhenUseOtherPlayerEnabled_SendsEndRpcWithPosition()
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.0f, true);
		this.context.LocalPlayerTransformMock.SetupGet(t => t.position).Returns(new Vector3(3.0f, 4.0f, 0.0f));
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(3.0f, 4.0f));
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Contains((byte)AcceleratorRole.AcceleratorRpc.End, this.context.WrittenBytes);
		Assert.Contains(3.0f, this.context.WrittenFloats);
		Assert.Contains(4.0f, this.context.WrittenFloats);
		AcceleratorStatus status = Assert.IsType<AcceleratorStatus>(role.Status);
		Assert.True(status.EnableUseButton);
		Assert.True(status.EnableVentButton);
	}

	[Fact]
	public void CleanUp_WhenUseOtherPlayerDisabled_DoesNotSendRpc()
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.0f, false);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenNoTransformer_LeavesStatusEnabled()
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.0f, true);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		AcceleratorStatus status = Assert.IsType<AcceleratorStatus>(role.Status);
		Assert.True(status.EnableUseButton);
		Assert.True(status.EnableVentButton);
	}

	[Fact]
	public void AllReset_WhenNoTransformer_LeavesStatusEnabled()
	{
		// Arrange
		AcceleratorRole role = createInitializedRole(1.0f, true);

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		AcceleratorStatus status = Assert.IsType<AcceleratorStatus>(role.Status);
		Assert.True(status.EnableUseButton);
		Assert.True(status.EnableVentButton);
	}

	private AcceleratorRole createInitializedRole(float speed, bool useOtherPlayer)
	{
		AcceleratorManager manager = new();
		manager.CreateRoleAllOption();
		AcceleratorRole role = Assert.IsType<AcceleratorRole>(manager.BaseRole);
		this.context.SetOptionSelection(manager.Loader, AcceleratorRole.Option.Speed, (int)MathF.Round((speed - 0.1f) / 0.1f));
		this.context.SetOptionSelection(manager.Loader, AcceleratorRole.Option.UseOtherPlayer, useOtherPlayer ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static MessageReader createReader(AcceleratorRole.AcceleratorRpc rpc, byte playerId, float x, float y)
	{
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)rpc)
			.Returns(playerId);
		readerMock.SetupSequence(r => r.ReadSingle())
			.Returns(x)
			.Returns(y);
		return readerMock.Object;
	}
}
