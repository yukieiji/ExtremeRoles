using System;
using System.Reflection;

using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class AssaultMasterTests : IDisposable
{
	private static readonly FieldInfo stockField = typeof(AssaultMaster)
		.GetField("stock", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo timerStockField = typeof(AssaultMaster)
		.GetField("timerStock", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo defaultKillCoolField = typeof(AssaultMaster)
		.GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo textField = typeof(AssaultMaster)
		.GetField("reduceKillCoolText", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;

	public AssaultMasterTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.AssaultMasterReload);
		}
		catch
		{
			Dispose();
			throw;
		}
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
	public void IsAbilityUse_WhenNoStock_ReturnsFalse()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		this.context.LocalPlayerMock.Object.killTimer = 10.0f;

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void HookBodyReport_AddsStockAndEnablesAbility()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		this.context.LocalPlayerMock.Object.killTimer = 10.0f;

		// Act
		role.HookBodyReport(
			this.context.LocalPlayerMock.Object,
			this.context.LocalPlayerInfoMock.Object,
			this.context.LocalPlayerInfoMock.Object);

		// Assert
		bool canUse = role.IsAbilityUse();
		int stock = (int)stockField.GetValue(role)!;
		int timerStock = (int)timerStockField.GetValue(role)!;
		Assert.True(canUse);
		Assert.Equal(1, stock);
		Assert.Equal(0, timerStock);
	}

	[Fact]
	public void HookReportButton_WhenStockOverflowsMax_AddsOverflowToTimerStock()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		role.HookBodyReport(
			this.context.LocalPlayerMock.Object,
			this.context.LocalPlayerInfoMock.Object,
			this.context.LocalPlayerInfoMock.Object);

		// Act
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Assert
		int stock = (int)stockField.GetValue(role)!;
		int timerStock = (int)timerStockField.GetValue(role)!;
		Assert.Equal(2, stock);
		Assert.Equal(2, timerStock);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenTimerStockPositive_ReducesReloadCoolTime()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		float initialCool = role.Button!.Behavior.CoolTime;
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(role.Button.Behavior.CoolTime < initialCool);
	}

	[Fact]
	public void UseAbility_WhenStockPositiveAndKillTimerSufficient_ReducesKillTimerAndClearsStocks()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		role.HookBodyReport(
			this.context.LocalPlayerMock.Object,
			this.context.LocalPlayerInfoMock.Object,
			this.context.LocalPlayerInfoMock.Object);
		this.context.LocalPlayerMock.Object.killTimer = 15.0f;

		// Act
		bool result = role.UseAbility();

		// Assert
		int stock = (int)stockField.GetValue(role)!;
		int timerStock = (int)timerStockField.GetValue(role)!;
		Assert.True(result);
		Assert.Equal(10.0f, this.context.LocalPlayerMock.Object.killTimer, 2);
		Assert.Equal(20.0f, role.KillCoolTime, 2);
		Assert.Equal(0, stock);
		Assert.Equal(0, timerStock);
	}

	[Fact]
	public void UseAbility_WhenReductionExceedsKillTimer_ClampsKillTimerAndBreaksEarly()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);
		this.context.LocalPlayerMock.Object.killTimer = 3.0f;
		role.KillCoolTime = 3.0f;

		// Act
		bool result = role.UseAbility();

		// Assert
		int stock = (int)stockField.GetValue(role)!;
		int timerStock = (int)timerStockField.GetValue(role)!;
		Assert.True(result);
		Assert.Equal(0.001f, this.context.LocalPlayerMock.Object.killTimer, 4);
		Assert.Equal(0.001f, role.KillCoolTime, 4);
		Assert.Equal(0, stock);
		Assert.Equal(0, timerStock);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenStockAvailable_ReducesKillCoolDecrementsStockAndResetsButton()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		role.HookBodyReport(
			this.context.LocalPlayerMock.Object,
			this.context.LocalPlayerInfoMock.Object,
			this.context.LocalPlayerInfoMock.Object);
		role.Button!.Behavior.SetCoolTime(12.0f);
		typeof(ExtremeAbilityButton)
			.GetField("<State>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role.Button, AbilityState.Ready);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);

		// Assert
		int stock = (int)stockField.GetValue(role)!;
		Assert.True(result);
		Assert.Equal(23.0f, role.KillCoolTime, 2);
		Assert.Equal(0, stock);
		Assert.Equal(AbilityState.CoolDown, role.Button.State);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenResetCoolTimeOnKillDisabled_DoesNotResetButtonState()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: false);
		role.CreateAbility();
		typeof(ExtremeAbilityButton)
			.GetField("<State>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role.Button, AbilityState.Ready);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(25.0f, role.KillCoolTime, 2);
		Assert.Equal(AbilityState.Ready, role.Button.State);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenNoStock_RestoresDefaultKillCool()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.KillCoolTime = 5.0f;
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(25.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void Update_WhenNoStock_DisplaysNoStockText()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		TextMeshPro? created = textField.GetValue(role) as TextMeshPro;
		Assert.NotNull(created);
		Assert.Equal("noStockNow", created.text);
	}

	[Fact]
	public void Update_WhenStockPositive_DisplaysFormattedReduceKillCoolText()
	{
		// Arrange
		int capturedArgCount = 0;
		this.context.TranslationMock
			.Setup(t => t.GetString("reduceKillCool", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns((string _, string _, Il2CppSystem.Object[] args) =>
			{
				capturedArgCount = args.Length;
				return "reduce:formatted";
			});
		this.context.TranslationMock
			.Setup(t => t.GetString("reduceKillCool", It.IsAny<string>(), It.IsAny<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>>()))
			.Returns((string _, string _, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object> args) =>
			{
				capturedArgCount = args.Length;
				return "reduce:formatted";
			});
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		role.HookBodyReport(
			this.context.LocalPlayerMock.Object,
			this.context.LocalPlayerInfoMock.Object,
			this.context.LocalPlayerInfoMock.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		TextMeshPro? created = textField.GetValue(role) as TextMeshPro;
		Assert.NotNull(created);
		Assert.Equal("reduce:formatted", created.text);
		Assert.Equal(1, capturedArgCount);
		Assert.Equal(1, (int)stockField.GetValue(role)!);
	}

	[Fact]
	public void ResetOnMeetingStart_RestoresDefaultKillCoolAndHidesText()
	{
		// Arrange
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.CreateAbility();
		Mock<GameObject> textGo = new(IntPtr.Zero);
		Mock<TextMeshPro> mockText = new(IntPtr.Zero);
		mockText.SetupGet(t => t.gameObject).Returns(textGo.Object);
		textField.SetValue(role, mockText.Object);
		role.KillCoolTime = 5.0f;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(25.0f, role.KillCoolTime, 2);
		textGo.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void GetFullDescription_FormatsStockMaxAndReloadCoolTime()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("AssaultMasterFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}/{1}/{2}");
		AssaultMaster role = createInitialized(resetCoolOnKill: true);
		role.HookBodyReport(
			this.context.LocalPlayerMock.Object,
			this.context.LocalPlayerInfoMock.Object,
			this.context.LocalPlayerInfoMock.Object);
		float expectedCool = role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityCoolTime);

		// Act
		string desc = role.GetFullDescription();

		// Assert
		Assert.Equal($"1/2/{expectedCool}", desc);
	}

	private AssaultMaster createInitialized(bool resetCoolOnKill)
	{
		AssaultMaster role = new();
		role.CreateRoleAllOption();
		if (!resetCoolOnKill)
		{
			this.context.SetOptionSelection(role.Loader, AssaultMaster.AssaultMasterOption.IsResetReloadCoolTimeWhenKill, 0);
		}
		role.Initialize();
		defaultKillCoolField.SetValue(role, 25.0f);
		role.KillCoolTime = 25.0f;
		return role;
	}
}
