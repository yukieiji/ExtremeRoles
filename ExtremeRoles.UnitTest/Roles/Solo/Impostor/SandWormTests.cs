using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SandWormTests : IDisposable
{
	private readonly RoleTestContext context;

	public SandWormTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.SandWorm);
		SandWorm role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(5.0f, role.Loader.GetValue<SandWorm.SandWormOption, float>(SandWorm.SandWormOption.KillCoolPenalty), 2);
		Assert.Equal(3.0f, role.Loader.GetValue<SandWorm.SandWormOption, float>(SandWorm.SandWormOption.AssaultKillCoolReduce), 2);
		Assert.Equal(2.0f, role.Loader.GetValue<SandWorm.SandWormOption, float>(SandWorm.SandWormOption.AssaultRange), 2);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenLightsOn_AddsPenaltyToKillCool()
	{
		// Arrange
		SandWorm role = createInitialized();
		role.KillCoolTime = 20.0f;
		Mock<Il2CppSystem.Collections.Generic.List<PlayerTask>> emptyTasks = RoleTestContext.CreateIl2CppListMock<PlayerTask>();
		this.context.LocalPlayerMock.SetupGet(p => p.myTasks).Returns(emptyTasks.Object);
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(25.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenLightsOff_ReducesKillCool()
	{
		// Arrange
		SandWorm role = createInitialized();
		role.KillCoolTime = 20.0f;
		Mock<PlayerTask> lightTask = new(IntPtr.Zero);
		lightTask.SetupGet(t => t.TaskType).Returns(TaskTypes.FixLights);
		Mock<Il2CppSystem.Collections.Generic.List<PlayerTask>> tasks = RoleTestContext.CreateIl2CppListMock(lightTask.Object);
		this.context.LocalPlayerMock.SetupGet(p => p.myTasks).Returns(tasks.Object);
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(17.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void SandWormAbilityBehavior_TryUseAbility_RespectsTimerStateAndCallback()
	{
		// Arrange
		Mock<Sprite> spriteMock = new(IntPtr.Zero);
		SandWorm.SandWormAbilityBehavior okBehavior = new("assault", spriteMock.Object, () => true, () => true);
		SandWorm.SandWormAbilityBehavior failBehavior = new("assault", spriteMock.Object, () => true, () => false);

		// Act
		bool timerBlocked = okBehavior.TryUseAbility(1.0f, AbilityState.Ready, out AbilityState s1);
		bool stateBlocked = okBehavior.TryUseAbility(0f, AbilityState.CoolDown, out AbilityState s2);
		bool callbackFalse = failBehavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState s3);
		bool success = okBehavior.TryUseAbility(0f, AbilityState.Ready, out AbilityState s4);

		// Assert
		Assert.False(timerBlocked);
		Assert.Equal(AbilityState.Ready, s1);
		Assert.False(stateBlocked);
		Assert.Equal(AbilityState.CoolDown, s2);
		Assert.False(callbackFalse);
		Assert.Equal(AbilityState.Ready, s3);
		Assert.True(success);
		Assert.Equal(AbilityState.CoolDown, s4);
	}

	private static SandWorm createInitialized()
	{
		SandWorm role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
