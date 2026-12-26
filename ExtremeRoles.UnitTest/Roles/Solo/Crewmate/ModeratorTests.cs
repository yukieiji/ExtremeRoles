using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using Moq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using Xunit;

using ExtremeRoles.Extension.Manager;
using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.CustomOption.Interfaces;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ModeratorTests : IDisposable
{
	private static readonly FieldInfo systemManagerInstanceField = typeof(ExtremeSystemTypeManager)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo cachedArrangeField = typeof(HudManagerExtension)
		.GetField("cachedArrange", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo textPopUpField = typeof(Moderator)
		.GetField("textPopUp", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo spriteCacheField = typeof(LruCache<string, Sprite>)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private readonly MockPlayerControlget_LocalPlayerHelper? previousLocalPlayerHelper;
	private readonly MockAmongUsClientget_InstanceHelper? previousClientHelper;
	private readonly MockLobbyBehaviourget_InstanceHelper? previousLobbyHelper;
	private readonly MockDestroyableSingletonget_InstanceHelper<HudManager>? previousHudHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<HudManager>? previousHudExistsHelper;
	private readonly MockDestroyableSingletonget_InstanceHelper<TranslationController>? previousTranslationHelper;
	private readonly MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>? previousTranslationExistsHelper;
	private readonly MockMessageWriterGetHelper? previousMessageWriterGetHelper;
	private readonly MockMessageReaderGetHelper? previousMessageReaderGetHelper;
	private readonly MockMessageExtensionsWriteNetObjectHelper? previousWriteNetObjectHelper;
	private readonly MockObjectInstantiateHelper? previousInstantiateHelper;
	private readonly MockObjectInstantiateHelper5? previousInstantiate5Helper;
	private readonly MockObjectInstantiateHelper6? previousInstantiate6Helper;
	private readonly MockObjectInstantiateHelper7? previousInstantiate7Helper;
	private readonly MockObjectInstantiateHelper10? previousInstantiate10Helper;
	private readonly MockObjectInstantiateHelper11? previousInstantiate11Helper;
	private readonly MockUnityActionop_ImplicitHelper? previousUnityActionImplicitHelper;
	private readonly MockVector3get_oneHelper? previousVector3OneHelper;
	private readonly MockCameraget_mainHelper? previousCameraMainHelper;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsManagerHelper;
	private readonly IExtremeSystemTypeManager? previousSystemManager;
	private readonly object? previousCachedArrange;
	private readonly object? previousSpriteCache;
	private readonly TextMeshPro? previousPrefabText;

	private readonly Mock<AmongUsClient> clientMock;
	private readonly Mock<PlayerControl> localPlayerMock;
	private readonly Mock<NetworkedPlayerInfo> localPlayerInfoMock;
	private readonly Mock<TextMeshPro> buttonLabelTextMock;
	private readonly Mock<Material> crewmateLabelMaterialMock;
	private readonly Mock<TextMeshPro> popUpBodyMock;
	private readonly List<bool> buttonSetActiveCalls = [];
	private readonly List<byte> writtenBytes = [];
	private readonly List<int> writtenPackedInts = [];
	private readonly List<(IOption option, int selection)> savedOptionSelections = [];

	public ModeratorTests()
	{
		this.previousLocalPlayerHelper = MockPlayerControlget_LocalPlayerHelper.Instance;
		this.previousClientHelper = MockAmongUsClientget_InstanceHelper.Instance;
		this.previousLobbyHelper = MockLobbyBehaviourget_InstanceHelper.Instance;
		this.previousHudHelper = MockDestroyableSingletonget_InstanceHelper<HudManager>.Instance;
		this.previousHudExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<HudManager>.Instance;
		this.previousTranslationHelper = MockDestroyableSingletonget_InstanceHelper<TranslationController>.Instance;
		this.previousTranslationExistsHelper = MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>.Instance;
		this.previousMessageWriterGetHelper = MockMessageWriterGetHelper.Instance;
		this.previousMessageReaderGetHelper = MockMessageReaderGetHelper.Instance;
		this.previousWriteNetObjectHelper = MockMessageExtensionsWriteNetObjectHelper.Instance;
		this.previousInstantiateHelper = MockObjectInstantiateHelper.Instance;
		this.previousInstantiate5Helper = MockObjectInstantiateHelper5.Instance;
		this.previousInstantiate6Helper = MockObjectInstantiateHelper6.Instance;
		this.previousInstantiate7Helper = MockObjectInstantiateHelper7.Instance;
		this.previousInstantiate10Helper = MockObjectInstantiateHelper10.Instance;
		this.previousInstantiate11Helper = MockObjectInstantiateHelper11.Instance;
		this.previousUnityActionImplicitHelper = MockUnityActionop_ImplicitHelper.Instance;
		this.previousVector3OneHelper = MockVector3get_oneHelper.Instance;
		this.previousCameraMainHelper = MockCameraget_mainHelper.Instance;
		this.previousGameOptionsManagerHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousSystemManager = systemManagerInstanceField.GetValue(null) as IExtremeSystemTypeManager;
		this.previousCachedArrange = cachedArrangeField.GetValue(null);
		this.previousSpriteCache = spriteCacheField.GetValue(null);
		this.previousPrefabText = Prefab.Text;

		try
		{
			MockSetupHelper.SetupUnityCommonMocks();
			MockSetupHelper.SetupObjectImplicitHelpers();
			MockSetupHelper.SetupExtremeSystemTypeManagerMock();

			Mock<MockVector3get_oneHelper> mockOne = new();
			mockOne.Setup(x => x.Invoke()).Returns(new Vector3(1f, 1f, 1f));
			MockVector3get_oneHelper.Instance = mockOne.Object;

			ExtremeRolesPlugin plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
			MockSetupHelper.SetupMockConfig(plugin);

			MockPlayerControlget_LocalPlayerHelper.Instance = null!;
			this.localPlayerMock = MockSetupHelper.SetupPlayerControlMocks();
			this.localPlayerInfoMock = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
			this.localPlayerInfoMock.SetupGet(d => d.PlayerId).Returns((byte)1);
			this.localPlayerInfoMock.SetupGet(d => d.IsDead).Returns(false);
			this.localPlayerInfoMock.SetupGet(d => d.Disconnected).Returns(false);
			this.localPlayerInfoMock.SetupGet(d => d.Object).Returns(this.localPlayerMock.Object);
			this.localPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)1);
			this.localPlayerMock.SetupGet(p => p.NetId).Returns((uint)10);
			this.localPlayerMock.SetupGet(p => p.CanMove).Returns(true);
			this.localPlayerMock.SetupGet(p => p.Data).Returns(this.localPlayerInfoMock.Object);

			MockSetupHelper.SetupGameOptionsManagerMock();
			MockSetupHelper.SetupOptionManager();

			this.clientMock = setupClientMock();
			setupHazelAndRpcMocks();

			Mock<TranslationController> mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
			mockTranslation
				.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
				.Returns((string id, string defaultStr, Il2CppSystem.Object[] _) => !string.IsNullOrEmpty(defaultStr) ? defaultStr : id);

			(this.buttonLabelTextMock, this.crewmateLabelMaterialMock, this.popUpBodyMock) = setupHudAndPopUpMocks();
			spriteCacheField.SetValue(null, null);
			Mock<Sprite> moderateSpriteMock = new(IntPtr.Zero);
			LruCache<string, Sprite>.Add($"{ObjectPath.ModeratorModerate}115", moderateSpriteMock.Object);
			setLobbyMode(false);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		for (int i = this.savedOptionSelections.Count - 1; i >= 0; i--)
		{
			var (option, selection) = this.savedOptionSelections[i];
			option.Selection = selection;
		}
		this.savedOptionSelections.Clear();

		systemManagerInstanceField.SetValue(null, this.previousSystemManager);
		cachedArrangeField.SetValue(null, this.previousCachedArrange);
		spriteCacheField.SetValue(null, this.previousSpriteCache);
		Prefab.Text = this.previousPrefabText;

		MockPlayerControlget_LocalPlayerHelper.Instance = this.previousLocalPlayerHelper!;
		MockAmongUsClientget_InstanceHelper.Instance = this.previousClientHelper!;
		MockLobbyBehaviourget_InstanceHelper.Instance = this.previousLobbyHelper!;
		MockDestroyableSingletonget_InstanceHelper<HudManager>.Instance = this.previousHudHelper!;
		MockDestroyableSingletonget_InstanceExistsHelper<HudManager>.Instance = this.previousHudExistsHelper!;
		MockDestroyableSingletonget_InstanceHelper<TranslationController>.Instance = this.previousTranslationHelper!;
		MockDestroyableSingletonget_InstanceExistsHelper<TranslationController>.Instance = this.previousTranslationExistsHelper!;
		MockMessageWriterGetHelper.Instance = this.previousMessageWriterGetHelper!;
		MockMessageReaderGetHelper.Instance = this.previousMessageReaderGetHelper!;
		MockMessageExtensionsWriteNetObjectHelper.Instance = this.previousWriteNetObjectHelper!;
		MockObjectInstantiateHelper.Instance = this.previousInstantiateHelper!;
		MockObjectInstantiateHelper5.Instance = this.previousInstantiate5Helper!;
		MockObjectInstantiateHelper6.Instance = this.previousInstantiate6Helper!;
		MockObjectInstantiateHelper7.Instance = this.previousInstantiate7Helper!;
		MockObjectInstantiateHelper10.Instance = this.previousInstantiate10Helper!;
		MockObjectInstantiateHelper11.Instance = this.previousInstantiate11Helper!;
		MockUnityActionop_ImplicitHelper.Instance = this.previousUnityActionImplicitHelper!;
		MockVector3get_oneHelper.Instance = this.previousVector3OneHelper!;
		MockCameraget_mainHelper.Instance = this.previousCameraMainHelper!;
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsManagerHelper!;
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Moderator);
		Moderator role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(60, role.Loader.GetValue<Moderator.ModeratorOption, int>(Moderator.ModeratorOption.AwakeTaskGage));
		Assert.Equal(30, role.Loader.GetValue<Moderator.ModeratorOption, int>(Moderator.ModeratorOption.MeetingTimerOffset));
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsZero_AwakesKeepsOtherVisionAndRegistersSystem()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Moderator.ModeratorOption.AwakeTaskGage, 0);
		setOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<ModdedMeetingTimeSystem>(ExtremeSystemType.ModdedMeetingTimeSystem, out _));
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsPositive_StaysAsleepDisablesOtherVisionAndRegistersSystem()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Moderator.ModeratorOption.AwakeTaskGage, 6);
		setOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<ModdedMeetingTimeSystem>(ExtremeSystemType.ModdedMeetingTimeSystem, out _));
	}

	[Theory]
	[InlineData(true, 6, true)]
	[InlineData(false, 0, true)]
	[InlineData(false, 6, false)]
	public void IsAwake_ReturnsExpectedValue(bool isLobby, int awakeTaskGageSelection, bool expectedIsAwake)
	{
		// Arrange
		setLobbyMode(isLobby);
		Moderator role = createInitializedModerator(awakeTaskGageSelection, false, 5);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.Equal(expectedIsAwake, isAwake);
	}

	[Theory]
	[InlineData(true, true)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	public void GetColoredRoleName_WhenAwakeOrTruthColor_ReturnsModeratorName(bool isTruthColor, bool isLobby)
	{
		// Arrange
		setLobbyMode(isLobby);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		string roleName = role.GetColoredRoleName(isTruthColor);

		// Assert
		Assert.Contains("Moderator", roleName);
		Assert.DoesNotContain("Crewmate", roleName);
	}

	[Fact]
	public void GetColoredRoleName_WhenNotAwakeAndNotTruthColor_ReturnsCrewmateName()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		string roleName = role.GetColoredRoleName(false);

		// Assert
		Assert.Contains("Crewmate", roleName);
		Assert.DoesNotContain("Moderator", roleName);
	}

	[Fact]
	public void GetFullDescription_WhenAwake_ReturnsModeratorFullDescription()
	{
		// Arrange
		setLobbyMode(true);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("ModeratorFullDescription", description);
	}

	[Fact]
	public void GetFullDescription_WhenNotAwake_ReturnsCrewmateFullDescription()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("CrewmateFullDescription", description);
	}

	[Fact]
	public void GetImportantText_WhenAwake_ReturnsModeratorImportantText()
	{
		// Arrange
		setLobbyMode(true);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("Moderator", text);
		Assert.DoesNotContain("crewImportantText", text);
	}

	[Fact]
	public void GetImportantText_WhenNotAwake_ReturnsCrewmateImportantText()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("Crewmate", text);
		Assert.Contains("crewImportantText", text);
	}

	[Fact]
	public void GetIntroDescription_WhenAwake_ReturnsModeratorIntroDescription()
	{
		// Arrange
		setLobbyMode(true);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		string desc = role.GetIntroDescription();

		// Assert
		Assert.Contains("ModeratorIntroDescription", desc);
	}

	[Fact]
	public void GetIntroDescription_WhenNotAwake_ReturnsCrewmateBlurb()
	{
		// Arrange
		setLobbyMode(false);
		Mock<RoleBehaviour> roleBehaviourMock = new(IntPtr.Zero);
		roleBehaviourMock.SetupGet(r => r.Blurb).Returns("CrewBlurb");
		this.localPlayerInfoMock.SetupGet(d => d.Role).Returns(roleBehaviourMock.Object);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		string desc = role.GetIntroDescription();

		// Assert
		Assert.Contains("CrewBlurb", desc);
	}

	[Theory]
	[InlineData(true, true)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	public void GetNameColor_WhenAwakeOrTruthColor_ReturnsModeratorColor(bool isTruthColor, bool isLobby)
	{
		// Arrange
		setLobbyMode(isLobby);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		Color color = role.GetNameColor(isTruthColor);

		// Assert
		Assert.Equal(ColorPalette.ModeratorByakuroku, color);
	}

	[Fact]
	public void GetNameColor_WhenNotAwakeAndNotTruthColor_ReturnsWhite()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(6, false, 5);

		// Act
		Color color = role.GetNameColor(false);

		// Assert
		Assert.Equal(Palette.White, color);
	}

	[Fact]
	public void Update_WhenNotAwakeAndTaskGageBelowThreshold_StaysAsleepAndHidesButton()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(6, true, 5);
		role.CreateAbility();
		this.buttonSetActiveCalls.Clear();
		PlayerControl rolePlayer = createPlayerWithTasks(1, 1, 2);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
		Assert.Equal([false], this.buttonSetActiveCalls);
	}

	[Fact]
	public void Update_WhenNotAwakeAndTaskGageMeetsThreshold_AwakesRestoresVisionAndShowsButton()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(6, true, 5);
		role.CreateAbility();
		this.buttonSetActiveCalls.Clear();
		PlayerControl rolePlayer = createPlayerWithTasks(1, 3, 5);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.Equal([true], this.buttonSetActiveCalls);
	}

	[Fact]
	public void Update_WhenNotAwakeWithNullButtonAndTaskGageBelowThreshold_StaysAsleep()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(6, true, 5);
		PlayerControl rolePlayer = createPlayerWithTasks(1, 0, 2);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
	}

	[Fact]
	public void Update_WhenNotAwakeWithNullButtonAndTaskGageMeetsThreshold_AwakesAndRestoresVision()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(6, true, 5);
		PlayerControl rolePlayer = createPlayerWithTasks(1, 2, 2);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
	}

	[Fact]
	public void Update_WhenAlreadyAwake_DoesNotUpdateButtonVisibility()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(0, true, 5);
		role.CreateAbility();
		this.buttonSetActiveCalls.Clear();
		PlayerControl rolePlayer = createPlayerWithTasks(1, 0, 2);

		// Act
		role.Update(rolePlayer);

		// Assert
		Assert.True(role.IsAwake);
		Assert.Empty(this.buttonSetActiveCalls);
	}

	[Fact]
	public void CreateAbility_CreatesCountButtonWithCrewmateLabel()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(0, false, 5);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		CountBehavior behavior = Assert.IsType<CountBehavior>(role.Button!.Behavior);
		Assert.Equal(2, behavior.AbilityCount);
		Assert.Same(this.crewmateLabelMaterialMock.Object, this.buttonLabelTextMock.Object.fontMaterial);
	}

	[Fact]
	public void UseAbility_WhenSystemNotRegistered_ReturnsFalse()
	{
		// Arrange
		setLobbyMode(false);
		Moderator role = createInitializedModerator(0, false, 5);
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenSystemRegisteredAndHost_UpdatesTempOffsetAddsPopUpAndReturnsTrue()
	{
		// Arrange
		setLobbyMode(false);
		this.clientMock.SetupGet(c => c.AmHost).Returns(true);
		Moderator role = createInitializedModerator(0, false, 5);
		bool hasSystem = ExtremeSystemTypeManager.Instance.TryGet<ModdedMeetingTimeSystem>(
			ExtremeSystemType.ModdedMeetingTimeSystem, out var system);
		if (!hasSystem || system is null)
		{
			throw new InvalidOperationException("ModdedMeetingTimeSystem was not registered.");
		}
		this.popUpBodyMock.Object.text = string.Empty;

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Equal(30, system.TempOffset);
		Assert.Equal("changeMeetingTime", this.popUpBodyMock.Object.text);
	}

	[Fact]
	public void UseAbility_WhenSystemRegisteredWithNullPopUp_UpdatesTempOffsetAndReturnsTrue()
	{
		// Arrange
		setLobbyMode(false);
		this.clientMock.SetupGet(c => c.AmHost).Returns(true);
		Moderator role = createInitializedModerator(0, false, 5);
		textPopUpField.SetValue(role, null);
		bool hasSystem = ExtremeSystemTypeManager.Instance.TryGet<ModdedMeetingTimeSystem>(
			ExtremeSystemType.ModdedMeetingTimeSystem, out var system);
		if (!hasSystem || system is null)
		{
			throw new InvalidOperationException("ModdedMeetingTimeSystem was not registered.");
		}

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Equal(30, system.TempOffset);
	}

	[Fact]
	public void UseAbility_WhenCalledTwice_AccumulatesTempOffset()
	{
		// Arrange
		setLobbyMode(false);
		this.clientMock.SetupGet(c => c.AmHost).Returns(true);
		Moderator role = createInitializedModerator(0, false, 5);
		bool hasSystem = ExtremeSystemTypeManager.Instance.TryGet<ModdedMeetingTimeSystem>(
			ExtremeSystemType.ModdedMeetingTimeSystem, out var system);
		if (!hasSystem || system is null)
		{
			throw new InvalidOperationException("ModdedMeetingTimeSystem was not registered.");
		}
		role.UseAbility();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.Equal(60, system.TempOffset);
	}

	[Theory]
	[InlineData(false, false, true, true)]
	[InlineData(true, false, true, false)]
	[InlineData(false, true, true, false)]
	[InlineData(false, false, false, false)]
	public void IsAbilityUse_ReturnsExpectedValue(bool isDead, bool disconnected, bool canMove, bool expectedCanUse)
	{
		// Arrange
		setLobbyMode(false);
		this.localPlayerInfoMock.SetupGet(d => d.IsDead).Returns(isDead);
		this.localPlayerInfoMock.SetupGet(d => d.Disconnected).Returns(disconnected);
		this.localPlayerMock.SetupGet(p => p.CanMove).Returns(canMove);
		Moderator role = createInitializedModerator(0, false, 5);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.Equal(expectedCanUse, canUse);
	}

	private Mock<AmongUsClient> setupClientMock()
	{
		Mock<AmongUsClient> mockClient = new(IntPtr.Zero);
		Mock<MockAmongUsClientget_InstanceHelper> mockClientHelper = new();
		mockClientHelper.Setup(h => h.Invoke()).Returns(mockClient.Object);
		MockAmongUsClientget_InstanceHelper.Instance = mockClientHelper.Object;
		return mockClient;
	}

	private void setupHazelAndRpcMocks()
	{
		Mock<MessageWriter> mockWriter = new(IntPtr.Zero);
		mockWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) =>
		{
			this.writtenBytes.Add(b);
		});
		mockWriter.Setup(w => w.WritePacked(It.IsAny<int>())).Callback((int v) =>
		{
			this.writtenPackedInts.Add(v);
		});
		mockWriter.Setup(w => w.ToByteArray(It.IsAny<bool>())).Returns(() =>
		{
			return new Mock<Il2CppStructArray<byte>>(IntPtr.Zero).Object;
		});

		this.clientMock
			.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(mockWriter.Object);

		Mock<MockMessageWriterGetHelper> mockWriterGet = new();
		mockWriterGet.Setup(g => g.Invoke(It.IsAny<SendOption>())).Returns(() =>
		{
			this.writtenBytes.Clear();
			this.writtenPackedInts.Clear();
			return mockWriter.Object;
		});
		MockMessageWriterGetHelper.Instance = mockWriterGet.Object;

		Mock<MockMessageReaderGetHelper> mockReaderGet = new();
		mockReaderGet.Setup(g => g.Invoke(It.IsAny<Il2CppStructArray<byte>>())).Returns(() =>
		{
			Mock<MessageReader> mockReader = new();
			byte[] byteSnapshot = [.. this.writtenBytes];
			int[] intSnapshot = [.. this.writtenPackedInts];
			this.writtenBytes.Clear();
			this.writtenPackedInts.Clear();

			var byteSeq = mockReader.SetupSequence(r => r.ReadByte());
			foreach (byte value in byteSnapshot)
			{
				byteSeq.Returns(value);
			}

			var intSeq = mockReader.SetupSequence(r => r.ReadPackedInt32());
			foreach (int value in intSnapshot)
			{
				intSeq.Returns(value);
			}

			return mockReader.Object;
		});
		MockMessageReaderGetHelper.Instance = mockReaderGet.Object;

		Mock<MockMessageExtensionsWriteNetObjectHelper> mockWriteNetObj = new();
		mockWriteNetObj.Setup(w => w.Invoke(It.IsAny<MessageWriter>(), It.IsAny<InnerNetObject>()));
		MockMessageExtensionsWriteNetObjectHelper.Instance = mockWriteNetObj.Object;
	}

	private (Mock<TextMeshPro> labelText, Mock<Material> crewMaterial, Mock<TextMeshPro> popUpBody) setupHudAndPopUpMocks()
	{
		Mock<GameObject> mockButtonGameObject = new(IntPtr.Zero);
		mockButtonGameObject.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool active) =>
		{
			this.buttonSetActiveCalls.Add(active);
		});

		Mock<GameObject> mockCoolTextGameObject = new(IntPtr.Zero);
		Mock<Transform> mockCoolTextTransform = new(IntPtr.Zero);
		mockCoolTextTransform.SetupProperty(t => t.localPosition);
		mockCoolTextTransform.SetupProperty(t => t.localScale);
		mockCoolTextGameObject.SetupGet(g => g.transform).Returns(mockCoolTextTransform.Object);

		Mock<GridArrange> mockGridArrange = new(IntPtr.Zero);
		mockGridArrange.Setup(g => g.ArrangeChilds());

		Mock<GameObject> mockParentGameObject = new(IntPtr.Zero);
		mockParentGameObject.SetupGet(g => g.gameObject).Returns(mockParentGameObject.Object);
		mockParentGameObject.Setup(g => g.GetComponent<GridArrange>()).Returns(mockGridArrange.Object);

		Mock<Transform> mockParentTransform = new(IntPtr.Zero);
		mockParentTransform.SetupGet(t => t.gameObject).Returns(mockParentGameObject.Object);

		Mock<Transform> mockTransform = new(IntPtr.Zero);
		mockTransform.SetupGet(t => t.parent).Returns(mockParentTransform.Object);
		mockTransform.Setup(t => t.FindChild(It.IsAny<string>())).Returns((Transform)null!);

		Mock<Material> mockButtonMaterial = new(IntPtr.Zero);
		mockButtonMaterial.Setup(m => m.SetFloat(It.IsAny<string>(), It.IsAny<float>()));

		Mock<Material> mockCrewMaterial = new(IntPtr.Zero);
		Mock<Material> mockUseLabelMaterial = new(IntPtr.Zero);

		Mock<SpriteRenderer> mockGraphic = new(IntPtr.Zero);
		mockGraphic.SetupProperty(s => s.sprite);
		mockGraphic.SetupProperty(s => s.color);
		mockGraphic.SetupProperty(s => s.enabled);
		mockGraphic.SetupGet(s => s.material).Returns(mockButtonMaterial.Object);

		Mock<TextMeshPro> mockLabelText = new(IntPtr.Zero);
		mockLabelText.SetupProperty(t => t.color);
		mockLabelText.SetupProperty(t => t.fontMaterial);
		mockLabelText.SetupProperty(t => t.text);

		Mock<TextMeshPro> mockUseLabelText = new(IntPtr.Zero);
		mockUseLabelText.SetupGet(t => t.fontMaterial).Returns(mockUseLabelMaterial.Object);

		Mock<TextMeshPro> mockCoolText = new(IntPtr.Zero);
		mockCoolText.SetupProperty(t => t.color);
		mockCoolText.SetupProperty(t => t.enableWordWrapping);
		mockCoolText.SetupProperty(t => t.alignment);
		mockCoolText.SetupProperty(t => t.text);
		mockCoolText.SetupGet(t => t.gameObject).Returns(mockCoolTextGameObject.Object);
		mockCoolText.SetupGet(t => t.transform).Returns(mockCoolTextTransform.Object);

		Mock<PersistentCallGroup> mockPersistentCalls = new(IntPtr.Zero);
		mockPersistentCalls.Setup(p => p.Clear());

		Mock<UnityEngine.UI.Button.ButtonClickedEvent> mockOnClick = new(IntPtr.Zero);
		mockOnClick.Setup(e => e.RemoveAllListeners());
		mockOnClick.Setup(e => e.AddListener(It.IsAny<UnityAction>()));
		mockOnClick.SetupGet(e => e.m_PersistentCalls).Returns(mockPersistentCalls.Object);

		FieldInfo? persistentCallsField = typeof(UnityEventBase)
			.GetField("m_PersistentCalls", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		persistentCallsField?.SetValue(mockOnClick.Object, mockPersistentCalls.Object);

		Mock<PassiveButton> mockPassiveButton = new(IntPtr.Zero);
		mockPassiveButton.SetupGet(p => p.OnClick).Returns(mockOnClick.Object);

		Mock<KillButton> mockKillButton = new(IntPtr.Zero);
		mockKillButton.SetupGet(b => b.transform).Returns(mockTransform.Object);
		mockKillButton.SetupGet(b => b.gameObject).Returns(mockButtonGameObject.Object);
		mockKillButton.SetupGet(b => b.graphic).Returns(mockGraphic.Object);
		mockKillButton.SetupGet(b => b.buttonLabelText).Returns(mockLabelText.Object);
		mockKillButton.SetupGet(b => b.cooldownTimerText).Returns(mockCoolText.Object);
		mockKillButton.Setup(b => b.GetComponent<PassiveButton>()).Returns(mockPassiveButton.Object);
		mockKillButton.SetupGet(b => b.isActiveAndEnabled).Returns(true);

		Mock<UseButton> mockUseButton = new(IntPtr.Zero);
		mockUseButton.SetupGet(b => b.buttonLabelText).Returns(mockUseLabelText.Object);
		mockUseButton.SetupGet(b => b.transform).Returns(mockTransform.Object);

		Mock<Sprite> mockSabotageSprite = new(IntPtr.Zero);
		Mock<SpriteRenderer> mockSabotageGraphic = new(IntPtr.Zero);
		mockSabotageGraphic.SetupGet(s => s.sprite).Returns(mockSabotageSprite.Object);

		Mock<SabotageButton> mockSabotageButton = new(IntPtr.Zero);
		mockSabotageButton.SetupGet(b => b.graphic).Returns(mockSabotageGraphic.Object);

		cachedArrangeField.SetValue(null, null);

		Mock<HudManager> hudMock = MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();
		hudMock.SetupGet(h => h.KillButton).Returns(mockKillButton.Object);
		hudMock.SetupGet(h => h.UseButton).Returns(mockUseButton.Object);
		hudMock.SetupGet(h => h.SabotageButton).Returns(mockSabotageButton.Object);

		Mock<RectTransform> mockRectTransform = new(IntPtr.Zero);
		mockRectTransform.SetupProperty(r => r.sizeDelta);

		Mock<GameObject> mockPopUpGameObject = new(IntPtr.Zero);
		mockPopUpGameObject.SetupProperty(g => g.layer);
		mockPopUpGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));

		Mock<Transform> mockPopUpTransform = new(IntPtr.Zero);
		mockPopUpTransform.SetupProperty(t => t.localPosition);

		Mock<TextMeshPro> mockPopUpBody = new(IntPtr.Zero);
		mockPopUpBody.SetupProperty(t => t.enableWordWrapping);
		mockPopUpBody.SetupProperty(t => t.alignment);
		mockPopUpBody.SetupProperty(t => t.text);
		mockPopUpBody.SetupGet(t => t.gameObject).Returns(mockPopUpGameObject.Object);
		mockPopUpBody.SetupGet(t => t.transform).Returns(mockPopUpTransform.Object);
		mockPopUpBody.Setup(t => t.GetComponent<RectTransform>()).Returns(mockRectTransform.Object);

		Prefab.Text = mockPopUpBody.Object;

		Mock<Transform> mockCameraTransform = new(IntPtr.Zero);
		Mock<Camera> mockCamera = new(IntPtr.Zero);
		mockCamera.SetupGet(c => c.transform).Returns(mockCameraTransform.Object);

		Mock<MockCameraget_mainHelper> mockCameraMain = new();
		mockCameraMain.Setup(c => c.Invoke()).Returns(mockCamera.Object);
		MockCameraget_mainHelper.Instance = mockCameraMain.Object;

		Mock<MockObjectInstantiateHelper> mockInstantiate = new();
		mockInstantiate
			.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Vector3>(), It.IsAny<Quaternion>()))
			.Returns((UnityEngine.Object original, Vector3 _, Quaternion _) => original);
		MockObjectInstantiateHelper.Instance = mockInstantiate.Object;

		Mock<MockObjectInstantiateHelper5> mockInstantiate5 = new();
		mockInstantiate5
			.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns((UnityEngine.Object original, Transform _) => ReferenceEquals(original, mockUseLabelMaterial.Object) ? mockCrewMaterial.Object : original);
		MockObjectInstantiateHelper5.Instance = mockInstantiate5.Object;

		Mock<MockObjectInstantiateHelper6> mockInstantiate6 = new();
		mockInstantiate6
			.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>(), It.IsAny<bool>()))
			.Returns((UnityEngine.Object original, Transform _, bool _) => original);
		MockObjectInstantiateHelper6.Instance = mockInstantiate6.Object;

		Mock<MockObjectInstantiateHelper7> mockInstantiate7 = new();
		mockInstantiate7
			.Setup(x => x.Invoke(It.IsAny<Material>()))
			.Returns(mockCrewMaterial.Object);
		MockObjectInstantiateHelper7.Instance = mockInstantiate7.Object;

		Mock<MockObjectInstantiateHelper10> mockInstantiate10 = new();
		mockInstantiate10
			.Setup(x => x.Invoke(It.IsAny<Il2CppSystem.Object>(), It.IsAny<Transform>()))
			.Returns((Il2CppSystem.Object original, Transform _) => ReferenceEquals(original, mockUseLabelMaterial.Object) ? mockCrewMaterial.Object : original);
		MockObjectInstantiateHelper10.Instance = mockInstantiate10.Object;

		Mock<MockObjectInstantiateHelper11> mockInstantiate11 = new();
		mockInstantiate11
			.Setup(x => x.Invoke(It.IsAny<Il2CppSystem.Object>(), It.IsAny<Transform>(), It.IsAny<bool>()))
			.Returns((Il2CppSystem.Object original, Transform _, bool _) => original);
		MockObjectInstantiateHelper11.Instance = mockInstantiate11.Object;

		Mock<MockUnityActionop_ImplicitHelper> mockUnityActionImplicit = new();
		mockUnityActionImplicit
			.Setup(x => x.Invoke(It.IsAny<Action>()))
			.Returns((Action action) => action != null ? new UnityAction(IntPtr.Zero) : null!);
		MockUnityActionop_ImplicitHelper.Instance = mockUnityActionImplicit.Object;

		return (mockLabelText, mockCrewMaterial, mockPopUpBody);
	}

	private void setLobbyMode(bool isLobby)
	{
		if (isLobby)
		{
			this.clientMock.SetupGet(c => c.GameState).Returns(InnerNetClient.GameStates.NotJoined);
			Mock<LobbyBehaviour> mockLobby = new(IntPtr.Zero);
			Mock<MockLobbyBehaviourget_InstanceHelper> mockLobbyHelper = new();
			mockLobbyHelper.Setup(x => x.Invoke()).Returns(mockLobby.Object);
			MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;
		}
		else
		{
			this.clientMock.SetupGet(c => c.GameState).Returns(InnerNetClient.GameStates.Started);
			Mock<MockLobbyBehaviourget_InstanceHelper> mockLobbyHelper = new();
			mockLobbyHelper.Setup(x => x.Invoke()).Returns((LobbyBehaviour)null!);
			MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;
		}
	}

	private Moderator createInitializedModerator(int awakeTaskGageSelection, bool hasOtherVision, int meetingTimerOffsetSelection)
	{
		Moderator role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Moderator.ModeratorOption.AwakeTaskGage, awakeTaskGageSelection);
		setOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, hasOtherVision ? 1 : 0);
		setOptionSelection(role.Loader, Moderator.ModeratorOption.MeetingTimerOffset, meetingTimerOffsetSelection);
		role.Initialize();
		return role;
	}

	private void setOptionSelection<T>(IOptionLoader loader, T optionKey, int selection) where T : struct, Enum
	{
		if (!loader.TryGet(optionKey, out IOption? option) || option is null)
		{
			throw new InvalidOperationException($"Option key '{optionKey}' was not found in loader.");
		}
		this.savedOptionSelections.Add((option, option.Selection));
		option.Selection = selection;
	}

	private static PlayerControl createPlayerWithTasks(byte playerId, int completedCount, int totalCount)
	{
		Mock<PlayerControl> playerMock = new(IntPtr.Zero);
		playerMock.SetupGet(p => p.PlayerId).Returns(playerId);

		Mock<NetworkedPlayerInfo> infoMock = new(IntPtr.Zero);
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskListMock = new(IntPtr.Zero);
		taskListMock.SetupGet(l => l.Count).Returns(totalCount);

		for (int i = 0; i < totalCount; i++)
		{
			int index = i;
			Mock<NetworkedPlayerInfo.TaskInfo> taskMock = new(IntPtr.Zero);
			taskMock.SetupGet(t => t.Complete).Returns(index < completedCount);
			taskListMock.Setup(l => l[index]).Returns(taskMock.Object);
		}

		infoMock.SetupGet(p => p.Tasks).Returns(taskListMock.Object);
		playerMock.SetupGet(p => p.Data).Returns(infoMock.Object);
		return playerMock.Object;
	}
}
