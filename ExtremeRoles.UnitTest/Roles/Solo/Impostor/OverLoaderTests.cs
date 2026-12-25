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

	[Fact]
	public void CreateAbility_UpdateAwake_AndAsleepDisplayInfo_CoverBranches()
	{
		// Arrange
		setGameOptions(2, 1);
		OverLoader role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, OverLoader.OverLoaderOption.AwakeImpostorNum, 0);
		this.context.SetOptionSelection(role.Loader, OverLoader.OverLoaderOption.AwakeKillCount, 1);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.OverLoaderOverLoad);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.OverLoaderDownLoad);
		this.context.SetLobbyMode(false);
		role.Initialize();
		role.CreateAbility();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		var prevTextColor = MockExtensionsToTextColorHelper.Instance;
		Mock<MockExtensionsToTextColorHelper> textColor = new();
		textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper.Instance = textColor.Object;
		try
		{
			// Act - asleep
			string asleepName = role.GetColoredRoleName(false);
			string asleepDesc = role.GetFullDescription();
			string asleepImportant = role.GetImportantText();
			string asleepIntro = role.GetIntroDescription();
			Color asleepColor = role.GetNameColor(false);
			string fakeOpt = role.GetFakeOptionString();
			bool useAsleep = role.IsAbilityUse();

			// Act - kill + update awakes
			var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
			role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
			role.Update(this.context.LocalPlayerMock.Object);
			bool useAwake = role.IsAbilityUse();
			role.ResetOnMeetingStart();
			role.ResetOnMeetingEnd(null);
			OverLoader.SwitchAbility(99, true);

			// Assert
			Assert.NotNull(role.Button);
			Assert.Contains("Impostor", asleepName);
			Assert.Equal("ImpostorFullDescription", asleepDesc);
			Assert.NotEmpty(asleepImportant);
			Assert.NotEmpty(asleepIntro);
			Assert.Equal(Palette.ImpostorRed, asleepColor);
			Assert.Equal(string.Empty, fakeOpt);
			Assert.False(useAsleep);
			Assert.True(role.IsAwake);
			Assert.True(useAwake);
		}
		finally
		{
			MockExtensionsToTextColorHelper.Instance = prevTextColor!;
		}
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
