using System;
using System.Reflection;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class LastWolfTests : IDisposable
{
	private static readonly FieldInfo visionInstanceField = typeof(ExtremeVisionModder)
		.GetField("<Instance>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo lightOffVisionField = typeof(LastWolf)
		.GetField("<LightOffVision>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo defaultCoolField = typeof(LastWolf)
		.GetField("defaultKillCool", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo noneAwakeKillCountField = typeof(LastWolf)
		.GetField("noneAwakeKillCount", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;
	private readonly MockExtensionsToTextColorHelper? previousTextColorHelper;
	private readonly object? previousVisionInstance;
	private readonly float previousLightOffVision;

	public LastWolfTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousTextColorHelper = MockExtensionsToTextColorHelper.Instance;
		this.previousVisionInstance = visionInstanceField.GetValue(null);
		this.previousLightOffVision = LastWolf.LightOffVision;
		this.context = new RoleTestContext();
		try
		{
			this.context.SetLobbyMode(false);
			this.context.AddCachedSprite(ObjectPath.LastWolfLightOff);

			Mock<MockExtensionsToTextColorHelper> textColor = new();
			textColor.Setup(h => h.Invoke(It.IsAny<Color>())).Returns("<color=#FF0000>");
			MockExtensionsToTextColorHelper.Instance = textColor.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		lightOffVisionField.SetValue(null, this.previousLightOffVision);
		visionInstanceField.SetValue(null, this.previousVisionInstance);
		MockExtensionsToTextColorHelper.Instance = this.previousTextColorHelper!;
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
	public void RoleSpecificInit_PreservesAwakedVisionAndRangeFlags()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, 1);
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

	[Fact]
	public void GetDisplayInfo_WhenAsleep_ReturnsImpostorStringsAndRedColor()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = createInitialized();

		// Act
		string asleepName = role.GetColoredRoleName(false);
		string asleepFull = role.GetFullDescription();
		string asleepImportant = role.GetImportantText();
		string asleepIntro = role.GetIntroDescription();
		Color asleepColor = role.GetNameColor(false);
		string truthName = role.GetColoredRoleName(true);
		string fakeOpt = role.GetFakeOptionString();

		// Assert
		Assert.Contains("Impostor", asleepName);
		Assert.Equal("ImpostorFullDescription", asleepFull);
		Assert.NotEmpty(asleepImportant);
		Assert.NotEmpty(asleepIntro);
		Assert.Equal(Palette.ImpostorRed, asleepColor);
		Assert.Contains("LastWolf", truthName);
		Assert.Equal(string.Empty, fakeOpt);
	}

	[Fact]
	public void GetDisplayInfo_WhenAwake_ReturnsLastWolfStringsAndTruthColor()
	{
		// Arrange
		setNumImpostors(1);
		LastWolf role = createInitialized();

		// Act
		string awakeName = role.GetColoredRoleName(false);
		string awakeDesc = role.GetFullDescription();
		string awakeImportant = role.GetImportantText();
		string awakeIntro = role.GetIntroDescription();
		Color awakeColor = role.GetNameColor(false);
		Color truthColor = role.GetNameColor(true);

		// Assert
		Assert.Contains("LastWolf", awakeName);
		Assert.Contains("LastWolf", awakeDesc);
		Assert.NotEmpty(awakeImportant);
		Assert.NotEmpty(awakeIntro);
		Assert.Equal(truthColor, awakeColor);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenAsleep_IncrementsNoneAwakeKillCount()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = createInitialized();
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(1, (int)noneAwakeKillCountField.GetValue(role)!);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenAwake_RestoresDefaultKillCool()
	{
		// Arrange
		setNumImpostors(1);
		LastWolf role = createInitialized();
		defaultCoolField.SetValue(role, 25.0f);
		role.KillCoolTime = 10.0f;
		var (victimMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victimMock.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(25.0f, role.KillCoolTime, 2);
	}

	[Fact]
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = createInitialized();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenAsleep_ReturnsFalse()
	{
		// Arrange
		setNumImpostors(2);
		setupVisionModder();
		LastWolf role = createInitialized();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenAwakeAndVisionResetted_ReturnsTrue()
	{
		// Arrange
		setNumImpostors(1);
		ExtremeVisionModder vision = setupVisionModder();
		vision.ResetModifier();
		LastWolf role = createInitialized();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenAwakeAndLightOffActive_ReturnsFalse()
	{
		// Arrange
		setNumImpostors(1);
		ExtremeVisionModder vision = setupVisionModder();
		vision.SetModifier(ExtremeVisionModder.Modifier.LastWolfLightOff);
		LastWolf role = createInitialized();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void Update_WhenAliveImpostorsExceedThreshold_StaysAsleep()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = createInitialized();
		role.CreateAbility();
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new LastWolf();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "DeadCrew", Vector3.zero, true, false);
		var (_, p3Info) = RoleTestContext.CreatePlayerMock(3, "AliveImp", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object, p3Info.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.False(role.IsAwake);
	}

	[Fact]
	public void Update_WhenAliveImpostorsMeetThreshold_AwakesRole()
	{
		// Arrange
		setNumImpostors(2);
		LastWolf role = createInitialized();
		role.CreateAbility();
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoleManager.GameRole[3] = new LastWolf();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "DeadCrew", Vector3.zero, true, false);
		var (_, p3Info) = RoleTestContext.CreatePlayerMock(3, "DeadImp", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object, p3Info.Object);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsAwake);
	}

	[Fact]
	public void UseAbility_SendsLightOffRpcAndSetsVisionModifier()
	{
		// Arrange
		setNumImpostors(1);
		ExtremeVisionModder vision = setupVisionModder();
		LastWolf role = createInitialized();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [byte.MaxValue];
		Assert.True(used);
		Assert.Equal(ExtremeVisionModder.Modifier.LastWolfLightOff, vision.CurrentModifier);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
	}

	[Fact]
	public void CleanUp_SendsLightOnRpcAndResetsVisionModifier()
	{
		// Arrange
		setNumImpostors(1);
		ExtremeVisionModder vision = setupVisionModder();
		vision.SetModifier(ExtremeVisionModder.Modifier.LastWolfLightOff);
		LastWolf role = createInitialized();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		byte[] expectedBytes = [byte.MinValue];
		Assert.Equal(ExtremeVisionModder.Modifier.None, vision.CurrentModifier);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
	}

	[Fact]
	public void ResetOnMeetingStart_WhenAwake_ReducesKillCoolAndResetsLight()
	{
		// Arrange
		setNumImpostors(1);
		ExtremeVisionModder vision = setupVisionModder();
		vision.SetModifier(ExtremeVisionModder.Modifier.LastWolfLightOff);
		LastWolf role = createInitialized();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "DeadCrew", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		role.KillCoolTime = 20.0f;
		this.context.ResetRpcBuffers();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		byte[] expectedBytes = [byte.MinValue];
		Assert.Equal(ExtremeVisionModder.Modifier.None, vision.CurrentModifier);
		Assert.Equal(19.6f, role.KillCoolTime, 2);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
	}

	private static ExtremeVisionModder setupVisionModder()
	{
		ExtremeVisionModder vision = new(IntPtr.Zero);
		FieldInfo? cachedPtrField = typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.NonPublic | BindingFlags.Instance);
		cachedPtrField?.SetValue(vision, (IntPtr)1);
		visionInstanceField.SetValue(null, vision);
		return vision;
	}

	private static LastWolf createInitialized()
	{
		LastWolf role = new();
		role.CreateRoleAllOption();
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
