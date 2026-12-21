using System;
using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate.CatPilgrim;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate.CatPilgrim;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CatPilgrimRoleTests : IDisposable
{
	private readonly Mock<AmongUsClient> clientMock;
	private readonly Mock<PlayerControl> localPlayerMock;
	private readonly MockPlayerControlget_LocalPlayerHelper? prevLocalPlayerHelper;
	private readonly MockLobbyBehaviourget_InstanceHelper? prevLobbyHelper;

	public CatPilgrimRoleTests()
	{
		this.prevLocalPlayerHelper = MockPlayerControlget_LocalPlayerHelper.Instance;
		this.prevLobbyHelper = MockLobbyBehaviourget_InstanceHelper.Instance;

		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupObjectImplicitHelpers();
		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();
		MockSetupHelper.SetupOptionManager();
		MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();

		ExtremeGameModeManager.Create(GameModes.Normal);

		this.clientMock = MockSetupHelper.SetupAmongUsClientMock();
		this.localPlayerMock = MockSetupHelper.SetupPlayerControlMocks();
		this.localPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)1);

		var mockRole = new Mock<RoleBehaviour>(IntPtr.Zero);
		mockRole.SetupGet(r => r.Blurb).Returns("Crewmate Intro Blurb");

		var mockInfo = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockInfo.SetupGet(i => i.Role).Returns(mockRole.Object);
		this.localPlayerMock.SetupGet(p => p.Data).Returns(mockInfo.Object);

		var mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
		mockTranslation.Setup(t => t.GetString(It.IsAny<StringNames>())).Returns("TestText");
		mockTranslation.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppReferenceArray<Il2CppSystem.Object>>())).Returns("TestText");
		mockTranslation.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns((string id, string defaultStr, Il2CppSystem.Object[] parts) => defaultStr ?? id);

		if (MockGameOptionsManagerget_InstanceHelper.Instance == null)
		{
			var mockGameOptions = new Mock<IGameOptions>(IntPtr.Zero);
			var mockGameOptionsManager = new Mock<GameOptionsManager>(IntPtr.Zero);
			mockGameOptionsManager.SetupGet(g => g.CurrentGameOptions).Returns(mockGameOptions.Object);

			var mockOptionsMgrHelper = new Mock<MockGameOptionsManagerget_InstanceHelper>();
			mockOptionsMgrHelper.Setup(h => h.Invoke()).Returns(mockGameOptionsManager.Object);
			MockGameOptionsManagerget_InstanceHelper.Instance = mockOptionsMgrHelper.Object;
		}

		this.setLobbyMode(false);
	}

	public void Dispose()
	{
		MockPlayerControlget_LocalPlayerHelper.Instance = this.prevLocalPlayerHelper;
		MockLobbyBehaviourget_InstanceHelper.Instance = this.prevLobbyHelper;
	}

	private void setLobbyMode(bool isLobby)
	{
		if (isLobby)
		{
			this.clientMock.SetupGet(c => c.GameState).Returns(InnerNetClient.GameStates.NotJoined);
			var mockLobby = new Mock<LobbyBehaviour>(IntPtr.Zero);
			var mockLobbyHelper = new Mock<MockLobbyBehaviourget_InstanceHelper>();
			mockLobbyHelper.Setup(x => x.Invoke()).Returns(mockLobby.Object);
			MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;
		}
		else
		{
			this.clientMock.SetupGet(c => c.GameState).Returns(InnerNetClient.GameStates.Started);
			var mockLobbyHelper = new Mock<MockLobbyBehaviourget_InstanceHelper>();
			mockLobbyHelper.Setup(x => x.Invoke()).Returns((LobbyBehaviour)null!);
			MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;
		}
	}

	[Fact]
	public void CreateRoleAllOption_RegistersCategoryInCrewmateTab()
	{
		// Arrange
		var role = new CatPilgrimRole();

		// Act
		role.CreateRoleAllOption();

		// Assert
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.CatPilgrim);
		bool found = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(found);
		Assert.NotNull(category);
	}

	[Fact]
	public void Initialize_LoadsDefaultOptionValuesAndStartsUnawakened()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		var status = Assert.IsType<CatPilgrimStatusModel>(role.Status);
		Assert.Equal(0.5f, status.Config.AwakeTaskGage);
		Assert.Equal(0.7f, status.Config.AbilityAwakeTaskGage);
		Assert.Equal(10.0f, status.Config.ReviveDelayTime);
		Assert.Equal(10.0f, status.Config.ActiveTime);
		Assert.Equal(1.5f, status.Config.MoveSpeed);
		Assert.Equal(1, status.Config.MaxKillCount);
		Assert.Equal(0, status.Config.KillRange);
		Assert.False(status.Config.ReviveHasOtherVision);
		Assert.False(role.IsAwake);
		Assert.False(role.CanKill);
		Assert.False(role.IsAssignGhostRole);
		Assert.NotNull(role.AbilityClass);
	}

	[Fact]
	public void Initialize_WhenAwakeTaskGageZero_StartsAwake()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		if (role.Loader.TryGet(CatPilgrimRole.Option.AwakeTaskGage, out var option) && option != null)
		{
			option.Selection = 0;
		}

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.IsAwake);
	}

	[Fact]
	public void GetColoredRoleName_WhenNotAwakeAndNotTruthColor_ReturnsCrewmate()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string name = role.GetColoredRoleName(false);

		// Assert
		Assert.Contains("Crewmate", name);
	}

	[Theory]
	[InlineData(true, false)]
	[InlineData(false, true)]
	[InlineData(true, true)]
	public void GetColoredRoleName_WhenAwakeOrTruthColor_ReturnsCatPilgrim(
		bool isTruthColor,
		bool isLobby)
	{
		// Arrange
		this.setLobbyMode(isLobby);
		var role = new CatPilgrimRole();

		// Act
		string name = role.GetColoredRoleName(isTruthColor);

		// Assert
		Assert.Contains("CatPilgrim", name);
	}

	[Fact]
	public void GetNameColor_WhenNotAwakeAndNotTruthColor_ReturnsWhite()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		Color color = role.GetNameColor(false);

		// Assert
		Assert.Equal(Palette.White, color);
	}

	[Fact]
	public void GetNameColor_WhenTruthColor_ReturnsCatPilgrimCream()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();

		// Act
		Color color = role.GetNameColor(true);

		// Assert
		Assert.Equal(ColorPalette.CatPilgrimCream, color);
	}

	[Fact]
	public void GetFullDescription_WhenNotAwake_ReturnsCrewmateFullDescription()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("CrewmateFullDescription", description);
	}

	[Fact]
	public void GetFullDescription_WhenAwake_ReturnsCatPilgrimFullDescription()
	{
		// Arrange
		this.setLobbyMode(true);
		var role = new CatPilgrimRole();

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("CatPilgrimFullDescription", description);
	}

	[Fact]
	public void GetImportantText_WhenNotAwake_ReturnsCrewImportantText()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("crewImportantText", text);
	}

	[Fact]
	public void GetIntroDescription_WhenNotAwake_ReturnsCrewmateBlurb()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		string intro = role.GetIntroDescription();

		// Assert
		Assert.Contains("Crewmate Intro Blurb", intro);
	}

	[Fact]
	public void GetFakeOptionString_ReturnsEmptyString()
	{
		// Arrange
		var role = new CatPilgrimRole();

		// Act
		string result = role.GetFakeOptionString();

		// Assert
		Assert.Equal(string.Empty, result);
	}

	[Fact]
	public void IsBlockShowRoleInfo_WhenWaitingToRevive_ReturnsTrue()
	{
		// Arrange
		this.setLobbyMode(false);
		var role = new CatPilgrimRole();
		role.CreateRoleAllOption();
		if (role.Loader.TryGet(CatPilgrimRole.Option.AbilityAwakeTaskGage, out var option) && option != null)
		{
			option.Selection = 0;
		}

		role.Initialize();
		var status = (CatPilgrimStatusModel)role.Status!;
		status.StartWaitingToRevive();

		// Act
		bool meetingBlocked = role.IsBlockShowMeetingRoleInfo();
		bool playingBlocked = role.IsBlockShowPlayingRoleInfo();

		// Assert
		Assert.True(meetingBlocked);
		Assert.True(playingBlocked);
	}
}
