using System;
using System.Reflection;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LastWolfTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;

	public LastWolfTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.LastWolf);
		LastWolf role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1, role.Loader.GetValue<LastWolf.LastWolfOption, int>(LastWolf.LastWolfOption.AwakeImpostorNum));
		Assert.Equal(2.0f, role.Loader.GetValue<LastWolf.LastWolfOption, float>(LastWolf.LastWolfOption.DeadPlayerNumBonus));
		Assert.Equal(2.5f, role.Loader.GetValue<LastWolf.LastWolfOption, float>(LastWolf.LastWolfOption.KillPlayerNumBonus));
		Assert.Equal(0.1f, role.Loader.GetValue<LastWolf.LastWolfOption, float>(LastWolf.LastWolfOption.LightOffVision));
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeImpNumLessThanNumImpostors_StaysAsleep()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.False(role.IsAwake);
		Assert.Equal(0.1f, LastWolf.LightOffVision, 2);
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeImpNumMeetsNumImpostors_AwakesImmediately()
	{
		// Arrange
		setNumImpostors(1);
		LastWolf role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.IsAwake);
	}

	[Fact]
	public void GetDisplayInfo_RespectsAwakeState()
	{
		// Arrange
		setNumImpostors(2);
		this.context.SetLobbyMode(false);
		LastWolf role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string asleepName = role.GetColoredRoleName(false);
		string asleepFull = role.GetFullDescription();
		Color asleepColor = role.GetNameColor(false);
		string truthName = role.GetColoredRoleName(true);

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.Equal("ImpostorFullDescription", asleepFull);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
		Assert.Contains("LastWolf", truthName);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenAsleepIncrementsCountAndWhenAwakeResetsKillCool()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		FieldInfo defaultCoolField = typeof(LastWolf).GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo countField = typeof(LastWolf).GetField("noneAwakeKillCount", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo isAwakeField = typeof(LastWolf).GetField("isAwake", BindingFlags.NonPublic | BindingFlags.Instance)!;
		defaultCoolField.SetValue(role, 25.0f);
		role.KillCoolTime = 10.0f;
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act (asleep)
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);
		int countAfterAsleepKill = (int)countField.GetValue(role)!;

		// Act (awake)
		isAwakeField.SetValue(role, true);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.Equal(1, countAfterAsleepKill);
		Assert.Equal(25.0f, role.KillCoolTime, 2);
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
