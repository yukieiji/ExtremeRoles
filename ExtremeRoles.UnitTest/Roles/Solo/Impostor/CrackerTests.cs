using System;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CrackerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;

	public CrackerTests()
	{
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.CrackerCrack);
	}

	public void Dispose()
	{
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjects!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Cracker);
		Cracker role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(1.0f, role.Loader.GetValue<Cracker.CrackerOption, float>(Cracker.CrackerOption.CanCrackDistance));
		Assert.False(role.Loader.GetValue<Cracker.CrackerOption, bool>(Cracker.CrackerOption.RemoveDeadBody));
	}

	[Fact]
	public void RoleSpecificInit_RegistersResetObjectSystem()
	{
		// Arrange
		Cracker role = createInitialized();

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ResetObjectSystem>(ExtremeSystemType.ResetObjectSystem, out _);
		Assert.True(exists);
	}

	[Fact]
	public void IsAbilityUse_WhenNoDeadBodies_ReturnsFalse()
	{
		// Arrange
		Cracker role = createInitialized();
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_SendsRpcAndReturnsTrue()
	{
		// Arrange
		Cracker role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;
		FieldInfo targetField = typeof(Cracker).GetField("targetDeadBodyId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetField.SetValue(role, (byte)2);
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void CrackDeadBody_WhenRemoveDisabled_DisablesBoxCollider()
	{
		// Arrange
		Cracker role = createInitialized();
		role.IsRemoveDeadBody = false;
		ExtremeRoleManager.GameRole[1] = role;
		var (_, targetInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(targetInfo.Object);

		Mock<BoxCollider2D> colliderMock = new(IntPtr.Zero);
		colliderMock.SetupProperty(c => c.enabled);
		colliderMock.Object.enabled = true;
		Mock<DeadBody> bodyMock = new(IntPtr.Zero);
		bodyMock.SetupGet(b => b.ParentId).Returns((byte)2);
		bodyMock.Setup(b => b.GetComponentInChildren<BoxCollider2D>()).Returns(colliderMock.Object);

		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>([bodyMock.Object]));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		Cracker.CrackDeadBody(1, 2);

		// Assert
		Assert.False(colliderMock.Object.enabled);
	}

	private static Cracker createInitialized()
	{
		Cracker role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
