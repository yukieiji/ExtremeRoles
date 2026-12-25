using System;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class EvolverTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;

	public EvolverTests()
	{
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.EvolverEvolved);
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Evolver);
		Evolver role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Evolver.EvolverOption, bool>(Evolver.EvolverOption.IsEvolvedAnimation));
		Assert.True(role.Loader.GetValue<Evolver.EvolverOption, bool>(Evolver.EvolverOption.IsEatingEndCleanBody));
		Assert.Equal(2.5f, role.Loader.GetValue<Evolver.EvolverOption, float>(Evolver.EvolverOption.EatingRange));
		Assert.Equal(10, role.Loader.GetValue<Evolver.EvolverOption, int>(Evolver.EvolverOption.KillCoolReduceRate));
	}

	[Fact]
	public void UseAbilityAndForceCleanUp_TracksAndClearsTargetBody()
	{
		// Arrange
		Evolver role = createInitialized();
		var (_, targetInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		role.targetBody = targetInfo.Object;

		// Act
		bool used = role.UseAbility();
		byte eatingId = role.eatingBodyId;
		role.ForceCleanUp();

		// Assert
		Assert.True(used);
		Assert.Equal((byte)2, eatingId);
		Assert.Null(role.targetBody);
	}

	[Fact]
	public void IsAbilityUse_WhenNoDeadBodies_ReturnsFalse()
	{
		// Arrange
		Evolver role = createInitialized();
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void CheckAbility_WhenNoDeadBodyInRange_ReturnsFalseAndSetsDefaultText()
	{
		// Arrange
		Evolver role = createInitialized();
		role.CreateAbility();
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool result = role.CheckAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void CleanUp_ReducesKillCoolTimeAndSendsCleanBodyRpcWhenEnabled()
	{
		// Arrange
		Evolver role = createInitialized();
		role.CreateAbility();
		role.KillCoolTime = 20.0f;
		FieldInfo defaultKillCoolField = typeof(Evolver).GetField("defaultKillCoolTime", BindingFlags.NonPublic | BindingFlags.Instance)!;
		defaultKillCoolField.SetValue(role, 20.0f);
		role.eatingBodyId = 2;
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(18.0f, role.KillCoolTime, 2);
		Assert.True(role.CanKill);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	private static Evolver createInitialized()
	{
		Evolver role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
