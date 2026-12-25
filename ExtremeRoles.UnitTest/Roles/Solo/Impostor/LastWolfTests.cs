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

	[Fact]
	public void CreateAbility_UpdateAwake_UseAbility_CleanUp_AndMeetingStart_CoverBranches()
	{
		// Arrange
		setNumImpostors(2);
		this.context.SetLobbyMode(false);
		this.context.AddCachedSprite(ExtremeRoles.Resources.ObjectPath.LastWolfLightOff);
		LastWolf role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();
		var visionInstance = (ExtremeRoles.Module.CustomMonoBehaviour.ExtremeVisionModder)
			System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(
				typeof(ExtremeRoles.Module.CustomMonoBehaviour.ExtremeVisionModder));
		FieldInfo? visionField = null;
		foreach (FieldInfo f in typeof(ExtremeRoles.Module.CustomMonoBehaviour.ExtremeVisionModder)
			.GetFields(BindingFlags.NonPublic | BindingFlags.Static))
		{
			if (f.FieldType == typeof(ExtremeRoles.Module.CustomMonoBehaviour.ExtremeVisionModder))
			{
				visionField = f;
				break;
			}
		}
		var prevVision = visionField?.GetValue(null);
		visionField?.SetValue(null, visionInstance);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "DeadCrew", Vector3.zero, true, false);
		var (_, p3Info) = RoleTestContext.CreatePlayerMock(3, "AliveImp", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[3] = new LastWolf();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object, p3Info.Object);
		var prevTextColor = MockExtensionsToTextColorHelper.Instance;
		Mock<MockExtensionsToTextColorHelper> textColor = new();
		textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
		MockExtensionsToTextColorHelper.Instance = textColor.Object;
		try
		{
			// Act - asleep display info
			string asleepImportant = role.GetImportantText();
			string asleepIntro = role.GetIntroDescription();
			string fakeOpt = role.GetFakeOptionString();
			bool useAsleep = role.IsAbilityUse();

			// Act - update with 2 alive imps stays asleep
			role.Update(this.context.LocalPlayerMock.Object);
			bool stillAsleep = !role.IsAwake;

			// Act - mark other imp dead -> update awakes
			p3Info.SetupGet(p => p.IsDead).Returns(true);
			role.Update(this.context.LocalPlayerMock.Object);
			bool awakeAfterUpdate = role.IsAwake;
			string awakeName = role.GetColoredRoleName(false);
			string awakeDesc = role.GetFullDescription();
			string awakeImportant = role.GetImportantText();
			string awakeIntro = role.GetIntroDescription();
			Color awakeColor = role.GetNameColor(false);
			Color truthColor = role.GetNameColor(true);

			// Act - UseAbility / CleanUp / ResetOnMeetingStart
			this.context.ResetRpcBuffers();
			role.KillCoolTime = 20.0f;
			bool used = role.UseAbility();
			bool useWhileActive = role.IsAbilityUse();
			role.CleanUp();
			role.ResetOnMeetingStart();
			role.ResetOnMeetingEnd(null);

			// Assert
			Assert.NotEmpty(asleepImportant);
			Assert.NotEmpty(asleepIntro);
			Assert.Equal(string.Empty, fakeOpt);
			Assert.False(useAsleep);
			Assert.True(stillAsleep);
			Assert.True(awakeAfterUpdate);
			Assert.Contains("LastWolf", awakeName);
			Assert.Contains("LastWolf", awakeDesc);
			Assert.NotEmpty(awakeImportant);
			Assert.NotEmpty(awakeIntro);
			Assert.Equal(truthColor, awakeColor);
			Assert.True(used);
			Assert.False(useWhileActive);
			Assert.True(role.KillCoolTime < 20.0f);
			Assert.True(this.context.StartRpcCallCount >= 2);
		}
		finally
		{
			visionField?.SetValue(null, prevVision);
			MockExtensionsToTextColorHelper.Instance = prevTextColor!;
		}
	}

	[Fact]
	public void RoleSpecificInit_PreservesAwakedVisionAndRangeFlags()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, ExtremeRoles.Roles.API.RoleCommonOption.HasOtherVision, 1);
		role.HasOtherKillRange = true;
		role.HasOtherKillCool = true;

		// Act
		role.Initialize();

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
		Assert.False(role.HasOtherKillCool);
		Assert.False(role.HasOtherKillRange);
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
