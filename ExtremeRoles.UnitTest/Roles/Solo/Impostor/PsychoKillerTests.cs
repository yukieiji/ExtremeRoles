using System;
using System.Reflection;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class PsychoKillerTests : IDisposable
{
	private readonly RoleTestContext context;

	public PsychoKillerTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.PsychoKiller);
		PsychoKiller role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(5, role.Loader.GetValue<PsychoKiller.PsychoKillerOption, int>(PsychoKiller.PsychoKillerOption.KillCoolReduceRate));
		Assert.Equal(2, role.Loader.GetValue<PsychoKiller.PsychoKillerOption, int>(PsychoKiller.PsychoKillerOption.CombMax));
		Assert.True(role.Loader.GetValue<PsychoKiller.PsychoKillerOption, bool>(PsychoKiller.PsychoKillerOption.CombResetWhenMeeting));
		Assert.False(role.Loader.GetValue<PsychoKiller.PsychoKillerOption, bool>(PsychoKiller.PsychoKillerOption.HasSelfKillTimer));
	}

	[Fact]
	public void TryRolePlayerKillTo_IncreasesComboAndReducesKillCoolUpToCombMax()
	{
		// Arrange
		PsychoKiller role = createInitialized(true, false);
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		float coolAfterFirst = role.KillCoolTime;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		float coolAfterSecond = role.KillCoolTime;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		float coolAfterThird = role.KillCoolTime;

		// Assert
		Assert.True(coolAfterFirst < 25.0f);
		Assert.True(coolAfterSecond < coolAfterFirst);
		Assert.Equal(coolAfterSecond, coolAfterThird, 3);
	}

	[Fact]
	public void ResetOnMeetingStart_ResetsKillCoolAndRespectsCombResetOption()
	{
		// Arrange
		PsychoKiller resetRole = createInitialized(true, false);
		PsychoKiller keepRole = createInitialized(false, false);
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		resetRole.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		keepRole.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		FieldInfo combField = typeof(PsychoKiller).GetField("combCount", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		resetRole.ResetOnMeetingStart();
		keepRole.ResetOnMeetingStart();

		// Assert
		Assert.Equal(0, (int)combField.GetValue(resetRole)!);
		Assert.Equal(1, (int)combField.GetValue(keepRole)!);
		Assert.Equal(25.0f, resetRole.KillCoolTime, 2);
		Assert.Equal(25.0f, keepRole.KillCoolTime, 2);
	}

	private PsychoKiller createInitialized(bool combResetWhenMeeting, bool hasSelfTimer)
	{
		PsychoKiller role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, PsychoKiller.PsychoKillerOption.CombResetWhenMeeting, combResetWhenMeeting ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, PsychoKiller.PsychoKillerOption.HasSelfKillTimer, hasSelfTimer ? 1 : 0);
		role.Initialize();
		FieldInfo defaultCoolField = typeof(PsychoKiller).GetField("defaultKillCoolTime", BindingFlags.NonPublic | BindingFlags.Instance)!;
		defaultCoolField.SetValue(role, 25.0f);
		role.KillCoolTime = 25.0f;
		return role;
	}
}
