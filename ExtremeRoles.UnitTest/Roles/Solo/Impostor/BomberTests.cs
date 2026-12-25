using System;
using System.Collections.Generic;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BomberTests : IDisposable
{
	private readonly RoleTestContext context;

	public BomberTests()
	{
		this.context = new RoleTestContext();
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Bomber);
		Bomber role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(2, role.Loader.GetValue<Bomber.BomberOption, int>(Bomber.BomberOption.ExplosionRange));
		Assert.Equal(50, role.Loader.GetValue<Bomber.BomberOption, int>(Bomber.BomberOption.ExplosionKillChance));
		Assert.True(role.Loader.GetValue<Bomber.BomberOption, bool>(Bomber.BomberOption.TellExplosion));
	}

	[Fact]
	public void UseAbilityAndCleanUp_EnqueuesBombTargetPlayerId()
	{
		// Arrange
		Bomber role = createInitialized();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		FieldInfo setTargetField = typeof(Bomber).GetField("setTargetPlayer", BindingFlags.NonPublic | BindingFlags.Instance)!;
		setTargetField.SetValue(role, targetMock.Object);

		// Act
		bool used = role.UseAbility();
		role.CleanUp();

		// Assert
		Assert.True(used);
		FieldInfo queueField = typeof(Bomber).GetField("bombPlayerId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Queue<byte> queue = (Queue<byte>)queueField.GetValue(role)!;
		Assert.Single(queue);
		Assert.Equal((byte)2, queue.Peek());
	}

	[Fact]
	public void ForceCleanUp_ClearsBombSettingPlayerWithoutEnqueue()
	{
		// Arrange
		Bomber role = createInitialized();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		FieldInfo setTargetField = typeof(Bomber).GetField("setTargetPlayer", BindingFlags.NonPublic | BindingFlags.Instance)!;
		setTargetField.SetValue(role, targetMock.Object);
		role.UseAbility();

		// Act
		role.ForceCleanUp();
		role.CleanUp();

		// Assert
		FieldInfo queueField = typeof(Bomber).GetField("bombPlayerId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Queue<byte> queue = (Queue<byte>)queueField.GetValue(role)!;
		Assert.Empty(queue);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenTellTextNull_DoesNotThrow()
	{
		// Arrange
		Bomber role = createInitialized();

		// Act
		Exception? ex = Record.Exception(() => role.ResetOnMeetingStart());

		// Assert
		Assert.Null(ex);
	}

	private static Bomber createInitialized()
	{
		Bomber role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
