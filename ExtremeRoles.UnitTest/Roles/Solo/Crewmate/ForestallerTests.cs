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
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Crewmate;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class ForestallerTests : IDisposable
{
	private static readonly FieldInfo systemManagerInstanceField = typeof(ExtremeSystemTypeManager)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo cachedArrangeField = typeof(HudManagerExtension)
		.GetField("cachedArrange", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo activeForestallersField = typeof(ForestallerSystem)
		.GetField("activeForestallers", BindingFlags.NonPublic | BindingFlags.Instance)!;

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
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsManagerHelper;
	private readonly IExtremeSystemTypeManager? previousSystemManager;
	private readonly object? previousCachedArrange;

	private readonly Mock<AmongUsClient> clientMock;
	private readonly Mock<PlayerControl> localPlayerMock;
	private readonly Mock<NetworkedPlayerInfo> localPlayerInfoMock;
	private readonly Mock<Sprite> sabotageSpriteMock;
	private readonly Mock<SpriteRenderer> buttonGraphicMock;
	private readonly Mock<TextMeshPro> buttonLabelTextMock;
	private readonly Mock<Material> crewmateLabelMaterialMock;
	private readonly List<bool> buttonSetActiveCalls = [];
	private readonly List<byte> writtenBytes = [];
	private readonly List<byte> sentSystemBytes = [];
	private readonly List<(IOption option, int selection)> savedOptionSelections = [];

	public ForestallerTests()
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
		this.previousGameOptionsManagerHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.previousSystemManager = systemManagerInstanceField.GetValue(null) as IExtremeSystemTypeManager;
		this.previousCachedArrange = cachedArrangeField.GetValue(null);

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

			(this.sabotageSpriteMock, this.buttonGraphicMock, this.buttonLabelTextMock, this.crewmateLabelMaterialMock) = setupHudManagerMock();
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
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsManagerHelper!;
	}

	[Fact]
	public void CreateRoleAllOption_CreatesAwakeTaskGageAndAbilityOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Forestaller);
		Forestaller role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.CrewmateTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(70, role.Loader.GetValue<Forestaller.Option, int>(Forestaller.Option.AwakeTaskGage));
		Assert.Equal(IRoleAbility.DefaultCoolTime, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityCoolTime));
		Assert.Equal(10.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime));
		Assert.Equal(3, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsZero_AwakesKeepsOtherVisionAndRegistersSystem()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Forestaller.Option.AwakeTaskGage, 0);
		setOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<ForestallerSystem>(ForestallerSystem.Type, out _));
	}

	[Fact]
	public void RoleSpecificInit_WhenAwakeTaskGageIsPositive_StaysAsleepDisablesOtherVisionAndRegistersSystem()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Forestaller.Option.AwakeTaskGage, 7);
		setOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<ForestallerSystem>(ForestallerSystem.Type, out _));
	}

	[Theory]
	[InlineData(true, 7, true)]
	[InlineData(false, 0, true)]
	[InlineData(false, 7, false)]
	public void IsAwake_ReturnsExpectedValue(bool isLobby, int awakeTaskGageSelection, bool expectedIsAwake)
	{
		// Arrange
		setLobbyMode(isLobby);
		Forestaller role = createInitializedForestaller(awakeTaskGageSelection, false);

		// Act
		bool isAwake = role.IsAwake;

		// Assert
		Assert.Equal(expectedIsAwake, isAwake);
	}

	[Theory]
	[InlineData(true, true)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	public void GetColoredRoleName_WhenAwakeOrTruthColor_ReturnsForestallerName(bool isTruthColor, bool isLobby)
	{
		// Arrange
		setLobbyMode(isLobby);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		string roleName = role.GetColoredRoleName(isTruthColor);

		// Assert
		Assert.Contains("Forestaller", roleName);
		Assert.DoesNotContain("Crewmate", roleName);
	}

	[Fact]
	public void GetColoredRoleName_WhenNotAwakeAndNotTruthColor_ReturnsCrewmateName()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		string roleName = role.GetColoredRoleName(false);

		// Assert
		Assert.Contains("Crewmate", roleName);
		Assert.DoesNotContain("Forestaller", roleName);
	}

	[Fact]
	public void GetFullDescription_WhenAwake_ReturnsForestallerFullDescription()
	{
		// Arrange
		setLobbyMode(true);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("ForestallerFullDescription", description);
	}

	[Fact]
	public void GetFullDescription_WhenNotAwake_ReturnsCrewmateFullDescription()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		string description = role.GetFullDescription();

		// Assert
		Assert.Equal("CrewmateFullDescription", description);
	}

	[Fact]
	public void GetImportantText_WhenAwake_ReturnsForestallerImportantText()
	{
		// Arrange
		setLobbyMode(true);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("Forestaller", text);
		Assert.DoesNotContain("crewImportantText", text);
	}

	[Fact]
	public void GetImportantText_WhenNotAwake_ReturnsCrewmateImportantText()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		string text = role.GetImportantText(true);

		// Assert
		Assert.Contains("Crewmate", text);
		Assert.Contains("crewImportantText", text);
	}

	[Fact]
	public void GetIntroDescription_WhenAwake_ReturnsForestallerIntroDescription()
	{
		// Arrange
		setLobbyMode(true);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		string desc = role.GetIntroDescription();

		// Assert
		Assert.Contains("ForestallerIntroDescription", desc);
	}

	[Fact]
	public void GetIntroDescription_WhenNotAwake_ReturnsCrewmateBlurb()
	{
		// Arrange
		setLobbyMode(false);
		Mock<RoleBehaviour> roleBehaviourMock = new(IntPtr.Zero);
		roleBehaviourMock.SetupGet(r => r.Blurb).Returns("Crewmate Intro Blurb");
		this.localPlayerInfoMock.SetupGet(i => i.Role).Returns(roleBehaviourMock.Object);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		string desc = role.GetIntroDescription();

		// Assert
		Assert.Contains("Crewmate Intro Blurb", desc);
	}

	[Theory]
	[InlineData(true, true)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	public void GetNameColor_WhenAwakeOrTruthColor_ReturnsForestallerSafeColor(bool isTruthColor, bool isLobby)
	{
		// Arrange
		setLobbyMode(isLobby);
		Forestaller role = createInitializedForestaller(7, false);

		// Act
		Color color = role.GetNameColor(isTruthColor);

		// Assert
		Assert.Equal(ColorPalette.ForestallerSafeColor, color);
	}

	[Fact]
	public void GetNameColor_WhenNotAwakeAndNotTruthColor_ReturnsWhite()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(7, false);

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
		Forestaller role = createInitializedForestaller(7, true);
		role.CreateAbility();
		this.buttonSetActiveCalls.Clear();
		PlayerControl player = createPlayerWithTasks(1, 1, 2);

		// Act
		role.Update(player);

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
		Assert.Equal([false], this.buttonSetActiveCalls);
		Assert.False(this.buttonGraphicMock.Object.enabled);
	}

	[Fact]
	public void Update_WhenNotAwakeAndTaskGageMeetsThreshold_AwakesRestoresVisionAndShowsButton()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(5, true);
		role.CreateAbility();
		this.buttonSetActiveCalls.Clear();
		PlayerControl player = createPlayerWithTasks(1, 1, 2);

		// Act
		role.Update(player);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.Equal([true], this.buttonSetActiveCalls);
		Assert.True(this.buttonGraphicMock.Object.enabled);
	}

	[Fact]
	public void Update_WhenNotAwakeWithNullButtonAndTaskGageBelowThreshold_StaysAsleep()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(7, true);
		PlayerControl player = createPlayerWithTasks(1, 1, 2);

		// Act
		role.Update(player);

		// Assert
		Assert.False(role.IsAwake);
		Assert.False(role.HasOtherVision);
	}

	[Fact]
	public void Update_WhenNotAwakeWithNullButtonAndTaskGageMeetsThreshold_AwakesAndRestoresVision()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(5, true);
		PlayerControl player = createPlayerWithTasks(1, 1, 2);

		// Act
		role.Update(player);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
	}

	[Fact]
	public void Update_WhenAlreadyAwake_DoesNotUpdateButtonVisibility()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, true);
		role.CreateAbility();
		this.buttonSetActiveCalls.Clear();
		PlayerControl player = createPlayerWithTasks(1, 0, 2);

		// Act
		role.Update(player);

		// Assert
		Assert.True(role.IsAwake);
		Assert.True(role.HasOtherVision);
		Assert.Empty(this.buttonSetActiveCalls);
	}

	[Fact]
	public void CreateAbility_CreatesActivatingCountButtonWithConfiguredOptionsAndCrewmateLabel()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		ActivatingCountBehavior behavior = Assert.IsType<ActivatingCountBehavior>(role.Button!.Behavior);
		Assert.Equal(IRoleAbility.DefaultCoolTime, behavior.CoolTime);
		Assert.Equal(10.0f, behavior.ActiveTime);
		Assert.Equal(3, behavior.AbilityCount);
		Assert.Equal("forestall", behavior.Graphic.Text);
		Assert.Same(this.sabotageSpriteMock.Object, behavior.Graphic.Img);
		Assert.Same(this.crewmateLabelMaterialMock.Object, this.buttonLabelTextMock.Object.fontMaterial);
	}

	[Fact]
	public void CreateAbility_AbilityOff_EndsForestall()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		role.CreateAbility();
		ForestallerSystem system = getRegisteredSystem();
		addActiveForestaller(system, 1);
		this.sentSystemBytes.Clear();

		// Act
		role.Button!.Behavior.AbilityOff();

		// Assert
		Assert.False(system.IsForestallActive);
		Assert.Equal([(byte)ExtremeSystemType.ForestallerSystem, (byte)ForestallerSystem.Ops.EndForestall], this.sentSystemBytes);
	}

	[Fact]
	public void CreateAbility_ForceAbilityOff_EndsForestall()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		role.CreateAbility();
		ForestallerSystem system = getRegisteredSystem();
		addActiveForestaller(system, 1);
		this.sentSystemBytes.Clear();

		// Act
		role.Button!.Behavior.ForceAbilityOff();

		// Assert
		Assert.False(system.IsForestallActive);
		Assert.Equal([(byte)ExtremeSystemType.ForestallerSystem, (byte)ForestallerSystem.Ops.EndForestall], this.sentSystemBytes);
	}

	[Fact]
	public void UseAbility_StartsForestallSendsRpcAndReturnsTrue()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		ForestallerSystem system = getRegisteredSystem();
		this.clientMock.Invocations.Clear();
		this.sentSystemBytes.Clear();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.True(system.IsForestallActive);
		Assert.Equal([(byte)ExtremeSystemType.ForestallerSystem, (byte)ForestallerSystem.Ops.StartForestall], this.sentSystemBytes);
		this.clientMock.Verify(
			c => c.StartRpcImmediately(
				this.localPlayerMock.Object.NetId,
				(byte)RPCOperator.Command.UpdateExtremeSystemType,
				SendOption.Reliable,
				-1),
			Times.Once());
	}

	[Theory]
	[InlineData(false, false, true, true)]
	[InlineData(true, false, true, false)]
	[InlineData(false, true, true, false)]
	[InlineData(false, false, false, false)]
	public void IsAbilityUse_ReturnsExpectedValue(bool isDead, bool disconnected, bool canMove, bool expectedCanUse)
	{
		// Arrange
		this.localPlayerInfoMock.SetupGet(d => d.IsDead).Returns(isDead);
		this.localPlayerInfoMock.SetupGet(d => d.Disconnected).Returns(disconnected);
		this.localPlayerMock.SetupGet(p => p.CanMove).Returns(canMove);
		Forestaller role = new();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.Equal(expectedCanUse, canUse);
	}

	[Fact]
	public void CleanUp_EndsForestallAndSendsRpc()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		ForestallerSystem system = getRegisteredSystem();
		addActiveForestaller(system, 1);
		this.clientMock.Invocations.Clear();
		this.sentSystemBytes.Clear();

		// Act
		role.CleanUp();

		// Assert
		Assert.False(system.IsForestallActive);
		Assert.Equal([(byte)ExtremeSystemType.ForestallerSystem, (byte)ForestallerSystem.Ops.EndForestall], this.sentSystemBytes);
		this.clientMock.Verify(
			c => c.StartRpcImmediately(
				this.localPlayerMock.Object.NetId,
				(byte)RPCOperator.Command.UpdateExtremeSystemType,
				SendOption.Reliable,
				-1),
			Times.Once());
	}

	[Fact]
	public void ResetOnMeetingStart_EndsForestall()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		ForestallerSystem system = getRegisteredSystem();
		addActiveForestaller(system, 1);
		this.sentSystemBytes.Clear();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.False(system.IsForestallActive);
		Assert.Equal([(byte)ExtremeSystemType.ForestallerSystem, (byte)ForestallerSystem.Ops.EndForestall], this.sentSystemBytes);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenSystemExists_RemovesOnlyKilledPlayer()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		ForestallerSystem system = getRegisteredSystem();
		addActiveForestaller(system, 1);
		addActiveForestaller(system, 2);
		PlayerControl killedPlayer = createPlayer(1);
		PlayerControl killerPlayer = createPlayer(3);

		// Act
		role.RolePlayerKilledAction(killedPlayer, killerPlayer);

		// Assert
		HashSet<byte> activeIds = getActiveForestallers(system);
		Assert.DoesNotContain((byte)1, activeIds);
		Assert.Contains((byte)2, activeIds);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenRolePlayerIsNull_LeavesActivePlayersIntact()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		ForestallerSystem system = getRegisteredSystem();
		addActiveForestaller(system, 1);
		PlayerControl killerPlayer = createPlayer(3);

		// Act
		role.RolePlayerKilledAction(null!, killerPlayer);

		// Assert
		HashSet<byte> activeIds = getActiveForestallers(system);
		Assert.Contains((byte)1, activeIds);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenSystemDoesNotExist_DoesNotRegisterSystem()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = new();
		PlayerControl killedPlayer = createPlayer(1);
		PlayerControl killerPlayer = createPlayer(3);

		// Act
		role.RolePlayerKilledAction(killedPlayer, killerPlayer);

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ForestallerSystem>(ForestallerSystem.Type, out _);
		Assert.False(exists);
	}

	[Fact]
	public void AllReset_WhenSystemExists_RemovesOnlyResetPlayer()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		ForestallerSystem system = getRegisteredSystem();
		addActiveForestaller(system, 1);
		addActiveForestaller(system, 2);
		PlayerControl resetPlayer = createPlayer(1);

		// Act
		role.AllReset(resetPlayer);

		// Assert
		HashSet<byte> activeIds = getActiveForestallers(system);
		Assert.DoesNotContain((byte)1, activeIds);
		Assert.Contains((byte)2, activeIds);
	}

	[Fact]
	public void AllReset_WhenRolePlayerIsNull_LeavesActivePlayersIntact()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = createInitializedForestaller(0, false);
		ForestallerSystem system = getRegisteredSystem();
		addActiveForestaller(system, 1);

		// Act
		role.AllReset(null!);

		// Assert
		HashSet<byte> activeIds = getActiveForestallers(system);
		Assert.Contains((byte)1, activeIds);
	}

	[Fact]
	public void AllReset_WhenSystemDoesNotExist_DoesNotRegisterSystem()
	{
		// Arrange
		setLobbyMode(false);
		Forestaller role = new();
		PlayerControl resetPlayer = createPlayer(1);

		// Act
		role.AllReset(resetPlayer);

		// Assert
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ForestallerSystem>(ForestallerSystem.Type, out _);
		Assert.False(exists);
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
		mockWriter.Setup(w => w.ToByteArray(It.IsAny<bool>())).Returns(() =>
		{
			this.sentSystemBytes.Clear();
			this.sentSystemBytes.AddRange(this.writtenBytes);
			return new Mock<Il2CppStructArray<byte>>(IntPtr.Zero).Object;
		});

		this.clientMock
			.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(mockWriter.Object);

		Mock<MockMessageWriterGetHelper> mockWriterGet = new();
		mockWriterGet.Setup(g => g.Invoke(It.IsAny<SendOption>())).Returns(() =>
		{
			this.writtenBytes.Clear();
			return mockWriter.Object;
		});
		MockMessageWriterGetHelper.Instance = mockWriterGet.Object;

		Mock<MockMessageReaderGetHelper> mockReaderGet = new();
		mockReaderGet.Setup(g => g.Invoke(It.IsAny<Il2CppStructArray<byte>>())).Returns(() =>
		{
			Mock<MessageReader> mockReader = new();
			byte[] snapshot = [.. this.writtenBytes];
			this.writtenBytes.Clear();
			var sequence = mockReader.SetupSequence(r => r.ReadByte());
			foreach (byte value in snapshot)
			{
				sequence.Returns(value);
			}
			return mockReader.Object;
		});
		MockMessageReaderGetHelper.Instance = mockReaderGet.Object;

		Mock<MockMessageExtensionsWriteNetObjectHelper> mockWriteNetObj = new();
		mockWriteNetObj.Setup(w => w.Invoke(It.IsAny<MessageWriter>(), It.IsAny<InnerNetObject>()));
		MockMessageExtensionsWriteNetObjectHelper.Instance = mockWriteNetObj.Object;
	}

	private (Mock<Sprite> sabotageSprite, Mock<SpriteRenderer> graphic, Mock<TextMeshPro> labelText, Mock<Material> crewMaterial) setupHudManagerMock()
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

		return (mockSabotageSprite, mockGraphic, mockLabelText, mockCrewMaterial);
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

	private Forestaller createInitializedForestaller(int awakeTaskGageSelection, bool hasOtherVision)
	{
		Forestaller role = new();
		role.CreateRoleAllOption();
		setOptionSelection(role.Loader, Forestaller.Option.AwakeTaskGage, awakeTaskGageSelection);
		setOptionSelection(role.Loader, RoleCommonOption.HasOtherVision, hasOtherVision ? 1 : 0);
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

	private static ForestallerSystem getRegisteredSystem()
	{
		bool exists = ExtremeSystemTypeManager.Instance.TryGet<ForestallerSystem>(ForestallerSystem.Type, out var system);
		Assert.True(exists);
		return system!;
	}

	private static void addActiveForestaller(ForestallerSystem system, byte playerId)
	{
		PlayerControl player = createPlayer(playerId);
		Mock<MessageReader> readerMock = new();
		readerMock.Setup(r => r.ReadByte()).Returns((byte)ForestallerSystem.Ops.StartForestall);
		system.UpdateSystem(player, readerMock.Object);
	}

	private static HashSet<byte> getActiveForestallers(ForestallerSystem system)
	{
		return (HashSet<byte>)activeForestallersField.GetValue(system)!;
	}

	private static PlayerControl createPlayer(byte playerId)
	{
		Mock<PlayerControl> playerMock = new(IntPtr.Zero);
		playerMock.SetupGet(p => p.PlayerId).Returns(playerId);
		return playerMock.Object;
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
