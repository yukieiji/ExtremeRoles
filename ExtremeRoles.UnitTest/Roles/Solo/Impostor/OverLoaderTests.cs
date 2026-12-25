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
public sealed class OverLoaderTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;

	public OverLoaderTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		setGameOptions(2, 1);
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
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.OverLoader);
		OverLoader role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(0, role.Loader.GetValue<OverLoader.OverLoaderOption, int>(OverLoader.OverLoaderOption.AwakeKillCount));
		Assert.Equal(75.0f, role.Loader.GetValue<OverLoader.OverLoaderOption, float>(OverLoader.OverLoaderOption.KillCoolReduceRate), 1);
		Assert.Equal(1.5f, role.Loader.GetValue<OverLoader.OverLoaderOption, float>(OverLoader.OverLoaderOption.MoveSpeed), 1);
	}

	[Fact]
	public void SwitchAbility_UpdatesIsOverLoadFlag()
	{
		// Arrange
		OverLoader role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;

		// Act
		OverLoader.SwitchAbility(1, true);
		bool whenOn = role.IsOverLoad;
		OverLoader.SwitchAbility(1, false);
		bool whenOff = role.IsOverLoad;

		// Assert
		Assert.True(whenOn);
		Assert.False(whenOff);
	}

	[Fact]
	public void UseAbilityAndCleanUp_ModifiesAndRestoresKillCoolAndRange()
	{
		// Arrange
		OverLoader role = createInitialized();
		ExtremeRoleManager.GameRole[1] = role;
		FieldInfo defaultCoolField = typeof(OverLoader).GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;
		FieldInfo defaultRangeField = typeof(OverLoader).GetField("defaultKillRange", BindingFlags.NonPublic | BindingFlags.Instance)!;
		defaultCoolField.SetValue(role, 20.0f);
		defaultRangeField.SetValue(role, 1);
		role.KillCoolTime = 20.0f;
		role.KillRange = 1;

		// Act
		bool used = role.UseAbility();
		float overLoadCool = role.KillCoolTime;
		int overLoadRange = role.KillRange;
		bool overLoadFlag = role.IsOverLoad;
		role.CleanUp();

		// Assert
		Assert.True(used);
		Assert.Equal(5.0f, overLoadCool, 2);
		Assert.Equal(2, overLoadRange);
		Assert.True(overLoadFlag);
		Assert.Equal(20.0f, role.KillCoolTime, 2);
		Assert.Equal(1, role.KillRange);
		Assert.False(role.IsOverLoad);
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsOverLoaderInfo()
	{
		// Arrange
		OverLoader role = createInitialized();
		this.context.SetLobbyMode(true);

		// Act
		string name = role.GetColoredRoleName(false);
		string desc = role.GetFullDescription();

		// Assert
		Assert.Contains("OverLoader", name);
		Assert.Equal("OverLoaderFullDescription", desc);
	}

	private static OverLoader createInitialized()
	{
		OverLoader role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}

	private static void setGameOptions(int numImpostors, int killDistance)
	{
		Mock<IGameOptions> optsMock = new(IntPtr.Zero);
		optsMock.Setup(o => o.GetInt(Int32OptionNames.NumImpostors)).Returns(numImpostors);
		optsMock.Setup(o => o.GetInt(Int32OptionNames.KillDistance)).Returns(killDistance);
		Mock<GameOptionsManager> mgrMock = new(IntPtr.Zero);
		mgrMock.SetupGet(m => m.CurrentGameOptions).Returns(optsMock.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(mgrMock.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = helper.Object;
	}
}
