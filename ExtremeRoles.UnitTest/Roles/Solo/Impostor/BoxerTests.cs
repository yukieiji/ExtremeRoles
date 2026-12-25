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
public sealed class BoxerTests : IDisposable
{
	private readonly RoleTestContext context;

	public BoxerTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Boxer);
		Boxer role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(3.0f, role.Loader.GetValue<Boxer.Option, float>(Boxer.Option.StraightChargeTime));
		Assert.Equal(1.2f, role.Loader.GetValue<Boxer.Option, float>(Boxer.Option.StraightRange));
		Assert.Equal(15, role.Loader.GetValue<Boxer.Option, int>(Boxer.Option.StraightFirstSpeed));
	}

	[Fact]
	public void UseAbility_ReturnsTrue()
	{
		// Arrange
		Boxer role = createInitialized();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void UseChargedAbility_WhenTargetIsNull_ReturnsFalse()
	{
		// Arrange
		Boxer role = createInitialized();

		// Act
		bool result = role.UseChargedAbility(1.0f);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseChargedAbility_WhenForceIsZero_ReturnsFalse()
	{
		// Arrange
		Boxer role = createInitialized();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(1.0f, 0f, 0f), false, false);
		FieldInfo targetField = typeof(Boxer).GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetField.SetValue(role, targetMock.Object);

		// Act
		bool result = role.UseChargedAbility(0.0f);

		// Assert
		Assert.False(result);
	}

	private static Boxer createInitialized()
	{
		Boxer role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
