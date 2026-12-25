using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ThiefTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;
	private readonly MockPhysics2DOverlapCircleAllHelper? previousOverlap;
	private readonly MockPhysicsHelpersAnythingBetweenHelper? previousAnythingBetween;

	public ThiefTests()
	{
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousOverlap = MockPhysics2DOverlapCircleAllHelper.Instance;
		this.previousAnythingBetween = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Thief);
	}

	public void Dispose()
	{
		MockPhysicsHelpersAnythingBetweenHelper.Instance = this.previousAnythingBetween!;
		MockPhysics2DOverlapCircleAllHelper.Instance = this.previousOverlap!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjects!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Thief);
		Thief role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(30, role.Loader.GetValue<Thief.ThiefOption, int>(Thief.ThiefOption.SetTimeOffset));
		Assert.Equal(5, role.Loader.GetValue<Thief.ThiefOption, int>(Thief.ThiefOption.SetNum));
		Assert.Equal(6, role.Loader.GetValue<Thief.ThiefOption, int>(Thief.ThiefOption.PickUpTimeOffset));
		Assert.True(role.Loader.GetValue<Thief.ThiefOption, bool>(Thief.ThiefOption.IsAddEffect));
	}

	[Fact]
	public void RoleSpecificInit_RegistersThiefMeetingTimeStealSystem()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ThiefMeetingTimeStealSystem>(ExtremeSystemType.ThiefMeetingTimeChange, out _);
		Assert.True(exists);
	}

	[Fact]
	public void IsAbilityUse_WhenNoDeadBodies_ReturnsFalse()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void CleanUp_WhenAddEffectFalse_UpdatesThiefSystemWithoutVideoLoad()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Thief.ThiefOption.IsAddEffect, 0);
		role.Initialize();

		// Act
		Exception? ex = Record.Exception(() => role.CleanUp());

		// Assert
		Assert.Null(ex);
	}

	[Fact]
	public void CreateAbility_IsAbilityUse_UseAbility_CheckAbility_AndCleanUp_CoverBodyBranches()
	{
		// Arrange
		Thief role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (_, bodyInfo) = RoleTestContext.CreatePlayerMock(2, "DeadBody", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, bodyInfo.Object);

		Mock<DeadBody> deadBody = new(IntPtr.Zero);
		deadBody.SetupGet(b => b.ParentId).Returns((byte)2);
		deadBody.SetupGet(b => b.TruePosition).Returns(Vector2.zero);
		Mock<Collider2D> collider = new(IntPtr.Zero);
		collider.Setup(c => c.CompareTag("DeadBody")).Returns(true);
		collider.Setup(c => c.GetComponent<DeadBody>()).Returns(deadBody.Object);
		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>([collider.Object]));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;
		Mock<MockPhysicsHelpersAnythingBetweenHelper> between = new();
		between.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>()))
			.Returns(false);
		MockPhysicsHelpersAnythingBetweenHelper.Instance = between.Object;
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		role.CreateAbility();
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		bool checkMatch = role.CheckAbility();
		deadBody.SetupGet(b => b.ParentId).Returns((byte)3);
		bool checkMismatch = role.CheckAbility();
		role.CleanUp();
		role.ForceCleanUp();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);
		Thief.AddEffect(2);

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(checkMatch);
		Assert.False(checkMismatch);
	}
}
