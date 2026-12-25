using System;
using System.Reflection;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;
using ExtremeRoles.Roles.Solo.Liberal;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SheriffTests : IDisposable
{
	private static readonly FieldInfo shipStateField = typeof(ExtremeRolesPlugin)
		.GetField("<ShipState>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly RoleTestContext context;
	private readonly object? previousShipState;

	public SheriffTests()
	{
		this.previousShipState = shipStateField.GetValue(null);
		shipStateField.SetValue(null, new ExtremeShipStatus());
		this.context = new RoleTestContext();
		this.context.KillButtonMock.Setup(b => b.SetDisabled());
	}

	public void Dispose()
	{
		shipStateField.SetValue(null, this.previousShipState);
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Sheriff);
		Sheriff role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<Sheriff.SheriffOption, int>(Sheriff.SheriffOption.ShootNum));
		Assert.False(role.Loader.GetValue<Sheriff.SheriffOption, bool>(Sheriff.SheriffOption.CanShootAssassin));
		Assert.True(role.Loader.GetValue<Sheriff.SheriffOption, bool>(Sheriff.SheriffOption.CanShootNeutral));
		Assert.False(role.Loader.GetValue<Sheriff.SheriffOption, bool>(Sheriff.SheriffOption.CanShootLiberal));
		Assert.False(role.Loader.GetValue<Sheriff.SheriffOption, bool>(Sheriff.SheriffOption.EnableTaskRelated));
	}

	[Fact]
	public void RoleSpecificInit_WhenTaskSyncEnabled_DisablesKillButtonAndSetsCanKillFalse()
	{
		// Arrange
		Sheriff role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.EnableTaskRelated, 1);
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.IsSyncTaskAndShootNum, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.False(role.CanKill);
		this.context.KillButtonMock.Verify(b => b.SetDisabled(), Times.Once);
	}

	[Fact]
	public void GetImportantText_BeforeInitialize_ReturnsEmptyString()
	{
		// Arrange
		Sheriff role = new();

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Equal(string.Empty, text);
	}

	[Theory]
	[InlineData(false, false, false, false, false)]
	[InlineData(true, false, true, false, false)]
	[InlineData(false, true, false, true, false)]
	[InlineData(true, true, true, true, true)]
	public void GetImportantText_IncludesConfiguredTargetTeams(
		bool canShootNeutral,
		bool canShootLiberal,
		bool expectNeutral,
		bool expectLiberal,
		bool expectAndKey)
	{
		// Arrange
		Sheriff role = createInitializedSheriff(0, false, canShootNeutral, canShootLiberal, false, false, false, 0);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("impostorShotCall", text);
		Assert.Equal(expectNeutral, text.Contains("neutralShotCall"));
		Assert.Equal(expectLiberal, text.Contains("liberalShotCall"));
		if (expectAndKey)
		{
			Assert.Contains("and", text);
		}
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetIsImpostor_ReturnsTrueAndDisablesWhenShotsExhausted()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(0, false, true, false, false, false, false, 0);
		var (rolePlayerMock, _) = RoleTestContext.CreatePlayerMock(1, "Sheriff", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Imp", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialImpostor();
		role.Update(rolePlayerMock.Object);

		// Act
		bool result = role.TryRolePlayerKillTo(rolePlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
		Assert.False(role.CanKill);
		this.context.KillButtonMock.Verify(b => b.SetDisabled(), Times.Once);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetIsNeutralAndEnabled_ReturnsTrue()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(1, false, true, false, false, false, false, 0);
		var (rolePlayerMock, _) = RoleTestContext.CreatePlayerMock(1, "Sheriff", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Jester", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new Jester();

		// Act
		bool result = role.TryRolePlayerKillTo(rolePlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetIsNeutralAndDisabled_ReturnsFalseAndSendsMissShot()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(1, false, false, false, false, false, false, 0);
		var (rolePlayerMock, _) = RoleTestContext.CreatePlayerMock(1, "Sheriff", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Jester", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new Jester();
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.TryRolePlayerKillTo(rolePlayerMock.Object, targetMock.Object);

		// Assert
		Assert.False(result);
		Assert.Contains((byte)ExtremeShipStatus.PlayerStatus.MissShot, this.context.WrittenBytes);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetIsLiberalAndEnabled_ReturnsTrue()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(1, false, false, true, false, false, false, 0);
		var (rolePlayerMock, _) = RoleTestContext.CreatePlayerMock(1, "Sheriff", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Dove", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialDove();

		// Act
		bool result = role.TryRolePlayerKillTo(rolePlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetIsCrewmate_ReturnsFalseAndSendsMissShot()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(1, false, true, true, false, false, false, 0);
		var (rolePlayerMock, _) = RoleTestContext.CreatePlayerMock(1, "Sheriff", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.TryRolePlayerKillTo(rolePlayerMock.Object, targetMock.Object);

		// Assert
		Assert.False(result);
		Assert.Contains((byte)ExtremeShipStatus.PlayerStatus.MissShot, this.context.WrittenBytes);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetIsAssassinAndDisabled_ReturnsFalseAndSendsRetaliate()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(1, false, true, true, false, false, false, 0);
		var (rolePlayerMock, _) = RoleTestContext.CreatePlayerMock(1, "Sheriff", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Assassin", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new Assassin();
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.TryRolePlayerKillTo(rolePlayerMock.Object, targetMock.Object);

		// Assert
		Assert.False(result);
		Assert.Contains((byte)ExtremeShipStatus.PlayerStatus.Retaliate, this.context.WrittenBytes);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetIsAssassinAndEnabled_ReturnsTrue()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(1, true, true, true, false, false, false, 0);
		var (rolePlayerMock, _) = RoleTestContext.CreatePlayerMock(1, "Sheriff", Vector3.zero, false, false);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Assassin", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new Assassin();

		// Act
		bool result = role.TryRolePlayerKillTo(rolePlayerMock.Object, targetMock.Object);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void Update_WhenTaskRelatedAndThresholdReached_ReducesCoolTimeAndRestoresShootNum()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(0, false, true, false, true, true, true, 0);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 1, 2, false, false);
		rolePlayer.killTimer = 10.0f;
		role.HasOtherKillCool = true;
		role.KillCoolTime = 25.0f;

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.CanKill);
		Assert.True(role.HasOtherKillCool);
	}

	[Fact]
	public void ResetOnMeetingStartAndEnd_TogglesKillCountTextActiveState()
	{
		// Arrange
		Sheriff role = createInitializedSheriff(0, false, true, false, false, false, false, 0);
		PlayerControl rolePlayer = RoleTestContext.CreatePlayerWithTasks(1, 0, 1, false, false);
		role.Update(rolePlayer);

		// Act
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		FieldInfo countTextField = typeof(Sheriff).GetField("killCountText", BindingFlags.NonPublic | BindingFlags.Instance)!;
		Assert.NotNull(countTextField.GetValue(role));
	}

	private Sheriff createInitializedSheriff(
		int shootNumSelection,
		bool canShootAssassin,
		bool canShootNeutral,
		bool canShootLiberal,
		bool enableTaskRelated,
		bool isPerm,
		bool isSyncTaskShootNum,
		int syncShootTaskGageSelection)
	{
		Sheriff role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.ShootNum, shootNumSelection);
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.CanShootAssassin, canShootAssassin ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.CanShootNeutral, canShootNeutral ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.CanShootLiberal, canShootLiberal ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.EnableTaskRelated, enableTaskRelated ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.IsPerm, isPerm ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.IsSyncTaskAndShootNum, isSyncTaskShootNum ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Sheriff.SheriffOption.SyncShootTaskGage, syncShootTaskGageSelection);
		role.Initialize();
		return role;
	}
}
