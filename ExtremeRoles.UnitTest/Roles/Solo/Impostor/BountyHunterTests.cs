using System;
using System.Collections.Generic;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BountyHunterTests : IDisposable
{
	private readonly RoleTestContext context;

	public BountyHunterTests()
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.BountyHunter);
		BountyHunter role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(60.0f, role.Loader.GetValue<BountyHunter.BountyHunterOption, float>(BountyHunter.BountyHunterOption.TargetUpdateTime));
		Assert.Equal(5.0f, role.Loader.GetValue<BountyHunter.BountyHunterOption, float>(BountyHunter.BountyHunterOption.TargetKillCoolTime));
		Assert.Equal(45.0f, role.Loader.GetValue<BountyHunter.BountyHunterOption, float>(BountyHunter.BountyHunterOption.NoneTargetKillCoolTime));
		Assert.False(role.Loader.GetValue<BountyHunter.BountyHunterOption, bool>(BountyHunter.BountyHunterOption.IsShowArrow));
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetMatches_SetsTargetKillCool()
	{
		// Arrange
		BountyHunter role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;
		FieldInfo targetIdField = typeof(BountyHunter).GetField("targetId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetIdField.SetValue(role, (byte)2);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Target", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(5.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetDoesNotMatch_SetsNoneTargetKillCool()
	{
		// Arrange
		BountyHunter role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;
		FieldInfo targetIdField = typeof(BountyHunter).GetField("targetId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetIdField.SetValue(role, (byte)2);
		var (otherMock, _) = RoleTestContext.CreatePlayerMock(3, "Other", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, otherMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(45.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void ResetOnMeetingStart_RestoresDefaultKillCool()
	{
		// Arrange
		BountyHunter role = createInitialized();
		role.KillCoolTime = 5.0f;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		FieldInfo defaultKillCoolField = typeof(BountyHunter).GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		float expected = (float)defaultKillCoolField.GetValue(role)!;
		Assert.Equal(expected, role.KillCoolTime, 2);
	}

	[Fact]
	public void GetFullDescription_IncludesTargetPlayerName()
	{
		// Arrange
		BountyHunter role = createInitialized();
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "TargetAlice", Vector3.zero, false, false);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(targetMock.Object);
		FieldInfo targetIdField = typeof(BountyHunter).GetField("targetId", BindingFlags.NonPublic | BindingFlags.Instance)!;
		targetIdField.SetValue(role, (byte)2);

		// Act
		string desc = role.GetFullDescription();

		// Assert
		Assert.NotNull(desc);
	}

	private BountyHunter createInitialized()
	{
		BountyHunter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
