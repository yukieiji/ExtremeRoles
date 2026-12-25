using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AssaultMasterTests : IDisposable
{
	private readonly RoleTestContext context;

	public AssaultMasterTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.AssaultMasterReload);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.AssaultMaster);
		AssaultMaster role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2, role.Loader.GetValue<AssaultMaster.AssaultMasterOption, int>(AssaultMaster.AssaultMasterOption.StockLimit));
		Assert.Equal(1, role.Loader.GetValue<AssaultMaster.AssaultMasterOption, int>(AssaultMaster.AssaultMasterOption.StockNumWhenReport));
		Assert.Equal(3, role.Loader.GetValue<AssaultMaster.AssaultMasterOption, int>(AssaultMaster.AssaultMasterOption.StockNumWhenMeetingButton));
		Assert.True(role.Loader.GetValue<AssaultMaster.AssaultMasterOption, bool>(AssaultMaster.AssaultMasterOption.IsResetReloadCoolTimeWhenKill));
	}

	[Fact]
	public void HookBodyReportAndMeetingButton_AddStockAndOverflowIntoTimerStock()
	{
		// Arrange
		AssaultMaster role = createInitialized();
		role.CreateAbility();
		this.context.LocalPlayerMock.Object.killTimer = 10.0f;
		Assert.False(role.IsAbilityUse());

		// Act
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		bool canUseAfterBody = role.IsAbilityUse();
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.True(canUseAfterBody);
		FieldInfo stockField = typeof(AssaultMaster).GetField("stock", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo timerStockField = typeof(AssaultMaster).GetField("timerStock", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Assert.Equal(2, (int)stockField.GetValue(role)!);
		Assert.Equal(2, (int)timerStockField.GetValue(role)!);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenTimerStockPositive_ReducesReloadCoolTime()
	{
		// Arrange
		AssaultMaster role = createInitialized();
		role.CreateAbility();
		float initialCool = role.Button!.Behavior.CoolTime;
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(role.Button.Behavior.CoolTime < initialCool);
	}

	[Fact]
	public void UseAbility_ReducesKillTimerAndResetsStocks()
	{
		// Arrange
		AssaultMaster role = createInitialized();
		role.CreateAbility();
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		this.context.LocalPlayerMock.Object.killTimer = 15.0f;

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Equal(10.0f, this.context.LocalPlayerMock.Object.killTimer, 2);
		Assert.False(role.IsAbilityUse());
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenStockAvailable_ReducesKillCoolAndDecrementsStock()
	{
		// Arrange
		AssaultMaster role = createInitialized();
		role.CreateAbility();
		role.KillCoolTime = 25.0f;
		role.HookBodyReport(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object, this.context.LocalPlayerInfoMock.Object);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(23.0f, role.KillCoolTime, 2);
		FieldInfo stockField = typeof(AssaultMaster).GetField("stock", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Assert.Equal(0, (int)stockField.GetValue(role)!);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenNoStock_RestoresDefaultKillCool()
	{
		// Arrange
		AssaultMaster role = createInitialized();
		role.KillCoolTime = 5.0f;
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(25.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void Update_CreatesAndUpdatesReduceKillCoolText()
	{
		// Arrange
		AssaultMaster role = createInitialized();
		role.CreateAbility();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);
		FieldInfo textField = typeof(AssaultMaster).GetField("reduceKillCoolText", BindingFlags.NonPublic | BindingFlags.Instance)!;
		object? created = textField.GetValue(role);

		// Assert
		Assert.NotNull(created);
	}

	[Fact]
	public void ResetOnMeetingStart_RestoresDefaultKillCool()
	{
		// Arrange
		AssaultMaster role = createInitialized();
		role.KillCoolTime = 5.0f;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(25.0f, role.KillCoolTime, 2);
	}

	private AssaultMaster createInitialized()
	{
		AssaultMaster role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		FieldInfo defaultKillCoolField = typeof(AssaultMaster).GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		defaultKillCoolField.SetValue(role, 25.0f);
		role.KillCoolTime = 25.0f;
		return role;
	}
}
