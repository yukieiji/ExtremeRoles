using System;
using System.Reflection;

using AmongUs.GameOptions;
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
public sealed class ShooterTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;

	public ShooterTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		setNumImpostors(2);
	}

	public void Dispose()
	{
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Shooter);
		Shooter role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Shooter.ShooterOption, bool>(Shooter.ShooterOption.IsInitAwake));
		Assert.Equal(1, role.Loader.GetValue<Shooter.ShooterOption, int>(Shooter.ShooterOption.AwakeKillNum));
		Assert.Equal(1, role.Loader.GetValue<Shooter.ShooterOption, int>(Shooter.ShooterOption.MaxShootNum));
		Assert.True(role.Loader.GetValue<Shooter.ShooterOption, bool>(Shooter.ShooterOption.NoneAwakeWhenShoot));
	}

	[Fact]
	public void Shoot_DecrementsShootNumAndDeawakesWhenConfigured()
	{
		// Arrange
		Shooter role = createInitialized(true, true);
		FieldInfo curShootField = typeof(Shooter).GetField("curShootNum", BindingFlags.NonPublic | BindingFlags.Instance)!;
		curShootField.SetValue(role, 2);

		// Act
		role.Shoot();

		// Assert
		Assert.Equal(1, (int)curShootField.GetValue(role)!);
		Assert.False(role.IsAwake);
		Assert.True(role.CanCallMeeting);
	}

	[Fact]
	public void HookReportButton_RespectsCanShootSelfCallMeetingOption()
	{
		// Arrange
		Shooter role = createInitialized(true, false);
		FieldInfo canShootField = typeof(Shooter).GetField("canShootThisMeeting", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo selfOptField = typeof(Shooter).GetField("canShootSelfCallMeeting", BindingFlags.NonPublic | BindingFlags.Instance)!;
		selfOptField.SetValue(role, false);
		var (_, otherInfo) = RoleTestContext.CreatePlayerMock(2, "Other", Vector3.zero, false, false);

		// Act (self call)
		role.HookReportButton(this.context.LocalPlayerMock.Object, this.context.LocalPlayerInfoMock.Object);
		bool selfAllowed = (bool)canShootField.GetValue(role)!;

		// Act (other call)
		role.HookReportButton(this.context.LocalPlayerMock.Object, otherInfo.Object);
		bool otherAllowed = (bool)canShootField.GetValue(role)!;

		// Assert
		Assert.False(selfAllowed);
		Assert.True(otherAllowed);
	}

	[Fact]
	public void TryRolePlayerKillTo_IncrementsKillCount()
	{
		// Arrange
		Shooter role = createInitialized(false, false);
		FieldInfo killCountField = typeof(Shooter).GetField("curKillCount", BindingFlags.NonPublic | BindingFlags.Instance)!;
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(1, (int)killCountField.GetValue(role)!);
	}

	[Fact]
	public void GetDisplayInfo_RespectsAwakeState()
	{
		// Arrange
		Shooter asleepRole = createInitialized(false, false);
		Shooter awakeRole = createInitialized(true, false);

		// Act
		string asleepName = asleepRole.GetColoredRoleName(false);
		Color asleepColor = asleepRole.GetNameColor(false);
		string awakeName = awakeRole.GetColoredRoleName(false);

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
		Assert.Contains("Shooter", awakeName);
	}

	private Shooter createInitialized(bool isInitAwake, bool noneAwakeWhenShoot)
	{
		Shooter role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.IsInitAwake, isInitAwake ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Shooter.ShooterOption.NoneAwakeWhenShoot, noneAwakeWhenShoot ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static void setNumImpostors(int numImpostors)
	{
		Mock<IGameOptions> optsMock = new(IntPtr.Zero);
		optsMock.Setup(o => o.GetInt(Int32OptionNames.NumImpostors)).Returns(numImpostors);
		Mock<GameOptionsManager> mgrMock = new(IntPtr.Zero);
		mgrMock.SetupGet(m => m.CurrentGameOptions).Returns(optsMock.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(mgrMock.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = helper.Object;
	}
}
