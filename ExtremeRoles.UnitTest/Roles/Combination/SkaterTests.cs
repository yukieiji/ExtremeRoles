using System;
using System.Collections.Generic;
using System.Reflection;

using MonoMod.RuntimeDetour;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SkaterTests : IDisposable
{
	private static readonly FieldInfo prevForceField = typeof(SkaterSkateBehaviour)
		.GetField("<PrevForce>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate bool GetEnabledOrig(Behaviour self);
	private delegate bool GetEnabledHook(GetEnabledOrig orig, Behaviour self);
	private delegate void SetEnabledOrig(Behaviour self, bool value);
	private delegate void SetEnabledHook(SetEnabledOrig orig, Behaviour self, bool value);

	private readonly RoleTestContext context;
	private readonly Dictionary<Behaviour, bool> enabledStates = [];
	private readonly Hook? getEnabledHook;
	private readonly Hook? setEnabledHook;

	public SkaterTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.SkaterSkateOn);
			this.context.AddCachedSprite(ObjectPath.SkaterSkateOff);

			MethodInfo getEnabled = typeof(Behaviour).GetProperty("enabled")!.GetGetMethod()!;
			MethodInfo setEnabled = typeof(Behaviour).GetProperty("enabled")!.GetSetMethod()!;
			this.getEnabledHook = new Hook(getEnabled, new GetEnabledHook((orig, self) =>
				this.enabledStates.TryGetValue(self, out bool value) && value));
			this.setEnabledHook = new Hook(setEnabled, new SetEnabledHook((orig, self, value) =>
				this.enabledStates[self] = value));
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.getEnabledHook?.Dispose();
		this.setEnabledHook?.Dispose();
		this.context.Dispose();
	}

	[Fact]
	public void SkaterManager_CreateOption_RegistersExpectedRoleAndOptions()
	{
		// Arrange
		SkaterManager manager = new();

		// Act
		manager.CreateRoleAllOption();
		ExtremeRoleId roleId = manager.BaseRole.Core.Id;
		float acceleration = manager.Loader.GetValue<Skater.Option, float>(Skater.Option.Acceleration);
		int maxSpeed = manager.Loader.GetValue<Skater.Option, int>(Skater.Option.MaxSpeed);

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Skater, roleId);
		Assert.Equal(1.25f, acceleration, 3);
		Assert.Equal(10, maxSpeed);
	}

	[Fact]
	public void SkaterStatus_WhenBehaviourIsNull_EnablesUseAndVentButtons()
	{
		// Arrange
		SkaterStatus status = new(5.0f);

		// Act
		bool enableUse = status.EnableUseButton;
		bool enableVent = status.EnableVentButton;

		// Assert
		Assert.True(enableUse);
		Assert.True(enableVent);
	}

	[Fact]
	public void SkaterStatus_WhenBehaviourEnabledAndSpeedExceedsThreshold_DisablesUseAndVent()
	{
		// Arrange
		SkaterStatus status = new(5.0f);
		SkaterSkateBehaviour behaviour = new(IntPtr.Zero);
		this.enabledStates[behaviour] = true;
		prevForceField.SetValue(behaviour, new Vector2(6.0f, 0.0f));
		status.Behaviour = behaviour;

		// Act
		bool enableUse = status.EnableUseButton;
		bool enableVent = status.EnableVentButton;

		// Assert
		Assert.False(enableUse);
		Assert.False(enableVent);
	}

	[Fact]
	public void SkaterStatus_WhenBehaviourEnabledAndWithinSpeedLimit_EnablesUseButton()
	{
		// Arrange
		SkaterStatus status = new(5.0f);
		SkaterSkateBehaviour behaviour = new(IntPtr.Zero);
		this.enabledStates[behaviour] = true;
		prevForceField.SetValue(behaviour, new Vector2(3.0f, 4.0f));
		status.Behaviour = behaviour;

		// Act
		bool enableUse = status.EnableUseButton;

		// Assert
		Assert.True(enableUse);
	}

	[Fact]
	public void SkaterStatus_WhenBehaviourDisabledAboveSpeedLimit_EnablesUseButton()
	{
		// Arrange
		SkaterStatus status = new(5.0f);
		SkaterSkateBehaviour behaviour = new(IntPtr.Zero);
		this.enabledStates[behaviour] = false;
		prevForceField.SetValue(behaviour, new Vector2(10.0f, 0.0f));
		status.Behaviour = behaviour;

		// Act
		bool enableUse = status.EnableUseButton;

		// Assert
		Assert.True(enableUse);
	}

	[Fact]
	public void CreateAbility_CreatesPassiveAbilityButton()
	{
		// Arrange
		Skater role = createInitializedSkater();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void UseAbility_EnablesBehaviourAndResetsForce()
	{
		// Arrange
		Skater role = createInitializedSkater();
		SkaterStatus status = Assert.IsType<SkaterStatus>(role.Status);
		SkaterSkateBehaviour behaviour = new(IntPtr.Zero);
		this.enabledStates[behaviour] = false;
		prevForceField.SetValue(behaviour, new Vector2(9.0f, 0.0f));
		status.Behaviour = behaviour;

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.True(this.enabledStates[behaviour]);
		Assert.Equal(Vector2.zero, behaviour.PrevForce);
	}

	[Fact]
	public void CleanUp_DisablesBehaviourAndResetsForce()
	{
		// Arrange
		Skater role = createInitializedSkater();
		SkaterStatus status = Assert.IsType<SkaterStatus>(role.Status);
		SkaterSkateBehaviour behaviour = new(IntPtr.Zero);
		this.enabledStates[behaviour] = true;
		prevForceField.SetValue(behaviour, new Vector2(9.0f, 0.0f));
		status.Behaviour = behaviour;

		// Act
		role.CleanUp();

		// Assert
		Assert.False(this.enabledStates[behaviour]);
		Assert.Equal(Vector2.zero, behaviour.PrevForce);
	}

	[Fact]
	public void ResetOnMeetingStart_DisablesBehaviour()
	{
		// Arrange
		Skater role = createInitializedSkater();
		SkaterStatus status = Assert.IsType<SkaterStatus>(role.Status);
		SkaterSkateBehaviour behaviour = new(IntPtr.Zero);
		this.enabledStates[behaviour] = true;
		status.Behaviour = behaviour;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.False(this.enabledStates[behaviour]);
	}

	[Fact]
	public void AllReset_DisablesBehaviour()
	{
		// Arrange
		Skater role = createInitializedSkater();
		SkaterStatus status = Assert.IsType<SkaterStatus>(role.Status);
		SkaterSkateBehaviour behaviour = new(IntPtr.Zero);
		this.enabledStates[behaviour] = true;
		status.Behaviour = behaviour;

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(this.enabledStates[behaviour]);
	}

	[Fact]
	public void IsAbilityUse_ReturnsFalseWhenSpeedExceedsCanUseThreshold()
	{
		// Arrange
		Skater role = createInitializedSkater();
		SkaterStatus status = Assert.IsType<SkaterStatus>(role.Status);
		SkaterSkateBehaviour behaviour = new(IntPtr.Zero);
		this.enabledStates[behaviour] = true;
		prevForceField.SetValue(behaviour, new Vector2(9999.0f, 0.0f));
		status.Behaviour = behaviour;

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	private static Skater createInitializedSkater()
	{
		SkaterManager manager = new();
		manager.CreateRoleAllOption();
		Skater role = Assert.IsType<Skater>(manager.BaseRole);
		role.Initialize();
		return role;
	}
}
