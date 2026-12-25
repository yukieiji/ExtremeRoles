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
public sealed class CarrierTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;

	public CarrierTests()
	{
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.CarrierCarry);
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Carrier);
		Carrier role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(5.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime));
		Assert.Equal(1.0f, role.Loader.GetValue<Carrier.CarrierOption, float>(Carrier.CarrierOption.CarryDistance));
		Assert.True(role.Loader.GetValue<Carrier.CarrierOption, bool>(Carrier.CarrierOption.CanReportOnCarry));
	}

	[Fact]
	public void CleanUp_WhenNotCarryingBody_DoesNotSendRpc()
	{
		// Arrange
		Carrier role = createInitialized();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void AllReset_WhenNotCarryingBody_DoesNotThrow()
	{
		// Arrange
		Carrier role = createInitialized();

		// Act
		Exception? ex = Record.Exception(() => role.AllReset(this.context.LocalPlayerMock.Object));

		// Assert
		Assert.Null(ex);
	}

	[Fact]
	public void Ability_WhenRoleOrPlayerNull_DoesNotThrow()
	{
		// Act
		Exception? ex = Record.Exception(() => Carrier.Ability(99, 1.0f, 2.0f, 2, true));

		// Assert
		Assert.Null(ex);
	}

	[Fact]
	public void IsAbilityUse_WhenNoDeadBodies_ReturnsFalse()
	{
		// Arrange
		Carrier role = createInitialized();
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(IntPtr.Zero));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	private static Carrier createInitialized()
	{
		Carrier role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
