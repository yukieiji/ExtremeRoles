using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HijackerTests : IDisposable
{
	private static readonly FieldInfo targetField = typeof(Hijacker)
		.GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo overrideShapeshiftMethod = typeof(Hijacker)
		.GetMethod("overrideShapeshift", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly Mock<FollowerCamera> followerCameraMock;
	private readonly Mock<MeshRenderer> shadowQuadMock;
	private readonly Mock<GameObject> shadowQuadGameObject;

	public HijackerTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.followerCameraMock = new Mock<FollowerCamera>(IntPtr.Zero);
			this.followerCameraMock.SetupProperty(c => c.Target);
			this.followerCameraMock.SetupProperty(c => c.enabled);

			Mock<Transform> parentTransform = new(IntPtr.Zero);
			parentTransform.Setup(t => t.GetComponent<FollowerCamera>()).Returns(this.followerCameraMock.Object);
			Mock<Transform> hudTransform = new(IntPtr.Zero);
			hudTransform.SetupGet(t => t.parent).Returns(parentTransform.Object);

			this.shadowQuadGameObject = new Mock<GameObject>(IntPtr.Zero);
			this.shadowQuadGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));
			this.shadowQuadMock = new Mock<MeshRenderer>(IntPtr.Zero);
			this.shadowQuadMock.SetupGet(s => s.gameObject).Returns(this.shadowQuadGameObject.Object);

			this.context.HudMock.SetupGet(h => h.transform).Returns(hudTransform.Object);
			this.context.HudMock.SetupGet(h => h.ShadowQuad).Returns(this.shadowQuadMock.Object);
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Hijacker);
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Hijacker);
		Hijacker role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(3, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.True(role.Loader.GetValue<Hijacker.Option, bool>(Hijacker.Option.IsRandomPlayer));
	}

	[Fact]
	public void RoleSpecificInit_InitializesHijackerStatusWithCanMoveTrue()
	{
		// Arrange
		Hijacker role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		HijackerStatus status = Assert.IsType<HijackerStatus>(role.Status);
		Assert.True(status.CanMove);
	}

	[Fact]
	public void CreateAbility_WhenRandomPlayerEnabled_CreatesNonChargingButton()
	{
		// Arrange
		Hijacker randomRole = createInitialized(isRandom: true);

		// Act
		randomRole.CreateAbility();

		// Assert
		Assert.NotNull(randomRole.Button);
		Assert.False(randomRole.Button.Behavior is IChargingBehavior);
	}

	[Fact]
	public void CreateAbility_WhenRandomPlayerDisabled_CreatesChargingButton()
	{
		// Arrange
		Hijacker selectRole = createInitialized(isRandom: false);

		// Act
		selectRole.CreateAbility();

		// Assert
		Assert.NotNull(selectRole.Button);
		IChargingBehavior charging = Assert.IsAssignableFrom<IChargingBehavior>(selectRole.Button.Behavior);
		Assert.Equal(float.MaxValue, charging.ChargeTime);
	}

	[Fact]
	public void IsAbilityUse_WhenAliveAndCanMove_ReturnsTrue()
	{
		// Arrange
		Hijacker role = createInitialized(isRandom: true);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_SwitchesCameraTargetDisablesMoveAndHidesShadowQuad()
	{
		// Arrange
		Hijacker role = createInitialized(isRandom: true);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(targetMock.Object);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Same(targetMock.Object, this.followerCameraMock.Object.Target);
		HijackerStatus status = Assert.IsType<HijackerStatus>(role.Status);
		Assert.False(status.CanMove);
		this.shadowQuadGameObject.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void ResetOnMeetingStart_AfterUseAbility_RestoresCameraTargetAndCanMove()
	{
		// Arrange
		Hijacker role = createInitialized(isRandom: true);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		PlayerCache.AddPlayerControl(targetMock.Object);
		role.UseAbility();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Same(this.context.LocalPlayerMock.Object, this.followerCameraMock.Object.Target);
		HijackerStatus status = Assert.IsType<HijackerStatus>(role.Status);
		Assert.True(status.CanMove);
		this.shadowQuadGameObject.Verify(g => g.SetActive(true), Times.Once);
	}

	[Fact]
	public void ResetOnMeetingStart_BeforeUseAbility_LeavesCameraTargetNull()
	{
		// Arrange
		Hijacker role = createInitialized(isRandom: true);

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Null(this.followerCameraMock.Object.Target);
		HijackerStatus status = Assert.IsType<HijackerStatus>(role.Status);
		Assert.True(status.CanMove);
	}

	[Fact]
	public void OverrideShapeshift_WhenPlayerNull_LeavesTargetNull()
	{
		// Arrange
		Hijacker selectRole = createInitialized(isRandom: false);
		selectRole.CreateAbility();

		// Act
		overrideShapeshiftMethod.Invoke(selectRole, [null]);

		// Assert
		Assert.Null(targetField.GetValue(selectRole));
	}

	[Fact]
	public void OverrideShapeshift_WhenNoPassiveButton_LeavesTargetNull()
	{
		// Arrange
		Hijacker selectRole = createInitialized(isRandom: false);
		selectRole.CreateAbility();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Selected", Vector3.zero, false, false);

		// Act
		overrideShapeshiftMethod.Invoke(selectRole, [p2.Object]);

		// Assert
		Assert.Null(targetField.GetValue(selectRole));
	}

	[Fact]
	public void UseAbility_WhenTargetAlreadySet_UsesPresetTarget()
	{
		// Arrange
		Hijacker role = createInitialized(isRandom: true);
		var (presetTarget, _) = RoleTestContext.CreatePlayerMock(3, "Preset", Vector3.zero, false, false);
		targetField.SetValue(role, presetTarget.Object);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Same(presetTarget.Object, this.followerCameraMock.Object.Target);
	}

	private Hijacker createInitialized(bool isRandom)
	{
		Hijacker role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Hijacker.Option.IsRandomPlayer, isRandom ? 1 : 0);
		role.Initialize();
		return role;
	}
}
