using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class HijackerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly Mock<FollowerCamera> followerCameraMock;
	private readonly Mock<MeshRenderer> shadowQuadMock;
	private readonly Mock<GameObject> shadowQuadGameObject;

	public HijackerTests()
	{
		this.context = new RoleTestContext();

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
		HijackerStatus? status = Assert.IsType<HijackerStatus>(role.Status);
		Assert.True(status.CanMove);
	}

	[Fact]
	public void UseAbility_SwitchesCameraTargetDisablesMoveAndHidesShadowQuad()
	{
		// Arrange
		Hijacker role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(targetMock.Object);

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
	public void ResetOnMeetingStart_RestoresCameraTargetAndCanMove()
	{
		// Arrange
		Hijacker role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(targetMock.Object);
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
	public void CreateAbility_CoversRandomAndSelectModes_AndIsAbilityUse_AndResetBeforeUse()
	{
		// Arrange
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Hijacker);
		Hijacker randomRole = new();
		randomRole.CreateRoleAllOption();
		randomRole.Initialize();

		Hijacker selectRole = new();
		selectRole.CreateRoleAllOption();
		this.context.SetOptionSelection(selectRole.Loader, Hijacker.Option.IsRandomPlayer, 0);
		selectRole.Initialize();

		// Act
		randomRole.CreateAbility();
		selectRole.CreateAbility();
		bool canUse = randomRole.IsAbilityUse();
		randomRole.ResetOnMeetingStart();
		randomRole.ResetOnMeetingEnd(null);

		// Act - overrideShapeshift with null player and valid player
		MethodInfo overrideMethod = typeof(Hijacker).GetMethod("overrideShapeshift", BindingFlags.NonPublic | BindingFlags.Instance)!;
		overrideMethod.Invoke(selectRole, [null]);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Selected", Vector3.zero, false, false);
		overrideMethod.Invoke(selectRole, [p2.Object]);

		// Assert
		Assert.NotNull(randomRole.Button);
		Assert.NotNull(selectRole.Button);
		Assert.True(canUse);
		Assert.Null(this.followerCameraMock.Object.Target);
	}

	[Fact]
	public void UseAbility_WhenTargetAlreadySet_UsesPresetTarget()
	{
		// Arrange
		Hijacker role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (presetTarget, _) = RoleTestContext.CreatePlayerMock(3, "Preset", Vector3.zero, false, false);
		FieldInfo targetField = typeof(Hijacker).GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetField.SetValue(role, presetTarget.Object);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Same(presetTarget.Object, this.followerCameraMock.Object.Target);
	}
}
