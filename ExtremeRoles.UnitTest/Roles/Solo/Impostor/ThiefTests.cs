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

	public ThiefTests()
	{
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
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
}
