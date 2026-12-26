using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using MonoMod.RuntimeDetour;
using Moq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

using ExtremeRoles.Extension.Manager;
using ExtremeRoles.Helper;
using ExtremeRoles.Module;
using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.CustomOption.Interfaces;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles;

internal sealed class RoleTestContext : IDisposable
{
	private static readonly FieldInfo systemManagerInstanceField = typeof(ExtremeSystemTypeManager)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo cachedArrangeField = typeof(HudManagerExtension)
		.GetField("cachedArrange", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo spriteCacheField = typeof(LruCache<string, Sprite>)
		.GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo playerCacheField = typeof(PlayerCache)
		.GetField("allPlayerControlCache", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo cachedAudioField = typeof(Sound)
		.GetField("cachedAudio", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo cachedBundleField = typeof(UnityObjectLoader)
		.GetField("cachedBundle", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo shipStateField = typeof(ExtremeRolesPlugin)
		.GetField("<ShipState>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo gameModeInstanceField = typeof(ExtremeRoles.GameMode.ExtremeGameModeManager)
		.GetField("<Instance>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo bodyGuardBlockMeetingKillField = typeof(ExtremeRoles.Roles.Solo.Crewmate.BodyGuard)
		.GetField("<IsBlockMeetingKill>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly FieldInfo arrowTemplateField = typeof(Arrow)
		.GetField("arrow", BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly MethodInfo typeFromPointerMethod = typeof(Il2CppType)
		.GetMethod("TypeFromPointerInternal", BindingFlags.NonPublic | BindingFlags.Static)!;

	private delegate Il2CppSystem.Type TypeFromPointerInternalOrig(IntPtr classPointer, string typeName, bool throwOnFailure);
	private delegate Il2CppSystem.Type TypeFromPointerInternalHook(TypeFromPointerInternalOrig orig, IntPtr classPointer, string typeName, bool throwOnFailure);

	private readonly MockPlayerControlget_LocalPlayerHelper? previousLocalPlayerHelper;
	private readonly MockPlayerControlget_AllPlayerControlsHelper? previousAllPlayerControlsHelper;
	private readonly MockAmongUsClientget_InstanceHelper? previousClientHelper;
	private readonly MockLobbyBehaviourget_InstanceHelper? previousLobbyHelper;
	private readonly MockGameDataget_InstanceHelper? previousGameDataHelper;
	private readonly MockShipStatusget_InstanceHelper? previousShipStatusHelper;
	private readonly MockMeetingHudget_InstanceHelper? previousMeetingHudHelper;
	private readonly MockExileControllerget_InstanceHelper? previousExileControllerHelper;
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsManagerHelper;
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
	private readonly Il2CppSystem.MockActionop_ImplicitHelper<float>? previousActionFloatImplicitHelper;
	private readonly MockEffectsLerpHelper? previousEffectsLerpHelper;
	private readonly MockVector3get_oneHelper? previousVector3OneHelper;
	private readonly MockVector2get_normalizedHelper? previousVector2NormalizedHelper;
	private readonly MockConstantsget_PlayersOnlyMaskHelper? previousPlayersOnlyMaskHelper;
	private readonly MockConstantsget_ShipAndObjectsMaskHelper? previousShipAndObjectsMaskHelper;
	private readonly MockConstantsget_UsablesHelper? previousUsablesHelper;
	private readonly MockConstantsShouldPlaySfxHelper? previousShouldPlaySfxHelper;
	private readonly MockPhysics2DOverlapCircleAllHelper? previousOverlapCircleAllHelper;
	private readonly MockPhysicsHelpersAnyNonTriggersBetweenHelper? previousAnyNonTriggersBetweenHelper;
	private readonly MockRandomget_valueHelper? previousRandomValueHelper;
	private readonly MockCameraget_mainHelper? previousCameraMainHelper;
	private readonly Dictionary<Sound.Type, AudioClip> previousCachedAudio;
	private readonly Dictionary<string, AssetBundle> previousCachedBundles;
	private readonly object? previousShipState;
	private ArrowBehaviour? previousArrowTemplate;
	private bool arrowTemplateModified;
	private readonly Dictionary<string, Dictionary<string, UnityEngine.Object>> bundleAssetMaps = [];
	private Hook? typeFromPointerHook;
	private readonly IExtremeSystemTypeManager? previousSystemManager;
	private readonly object? previousCachedArrange;
	private readonly object? previousSpriteCache;
	private readonly TextMeshPro? previousPrefabText;
	private readonly List<KeyValuePair<byte, SingleRoleBase>> previousGameRoles = [];
	private readonly List<PlayerControl> previousPlayerCache = [];
	private readonly object? previousGameModeManager;
	private readonly bool previousBodyGuardBlockMeetingKill;
	private bool capturedGameRoles;
	private bool capturedPlayerCache;
	private bool capturedGameModeAndBodyGuard;
	private readonly List<(IOption option, int selection)> savedOptionSelections = [];
	private readonly List<bool> buttonSetActiveCalls = [];
	private readonly List<byte> writtenBytes = [];
	private readonly List<int> writtenPackedInts = [];
	private readonly List<float> writtenFloats = [];
	private readonly List<bool> writtenBools = [];
	private readonly List<string> writtenStrings = [];
	private readonly List<ulong> writtenUlongs = [];
	private readonly List<byte> lastSentSystemBytes = [];
	private readonly List<int> lastSentSystemPackedInts = [];
	private readonly List<float> lastSentSystemFloats = [];
	private readonly List<bool> lastSentSystemBools = [];
	private readonly ExtremeRolesPlugin? previousPluginInstance;
	private readonly BepInEx.Configuration.ConfigFile? previousPluginConfig;
	private string? tempConfigFilePath;

	public Mock<AmongUsClient> ClientMock { get; } = null!;
	public Mock<PlayerControl> LocalPlayerMock { get; } = null!;
	public Mock<NetworkedPlayerInfo> LocalPlayerInfoMock { get; } = null!;
	public Mock<Transform> LocalPlayerTransformMock { get; } = null!;
	public Mock<RoleBehaviour> LocalRoleBehaviourMock { get; } = null!;
	public Mock<HudManager> HudMock { get; } = null!;
	public Mock<KillButton> KillButtonMock { get; } = null!;
	public Mock<TextMeshPro> ButtonLabelTextMock { get; } = null!;
	public Mock<Material> CrewmateLabelMaterialMock { get; } = null!;
	public Mock<TextMeshPro> PopUpBodyMock { get; } = null!;
	public Mock<Sprite> SabotageSpriteMock { get; } = null!;
	public Mock<TranslationController> TranslationMock { get; } = null!;
	public IReadOnlyList<bool> ButtonSetActiveCalls => this.buttonSetActiveCalls;
	public IReadOnlyList<byte> WrittenBytes => this.writtenBytes;
	public IReadOnlyList<int> WrittenPackedInts => this.writtenPackedInts;
	public IReadOnlyList<float> WrittenFloats => this.writtenFloats;
	public IReadOnlyList<bool> WrittenBools => this.writtenBools;
	public IReadOnlyList<string> WrittenStrings => this.writtenStrings;
	public IReadOnlyList<ulong> WrittenUlongs => this.writtenUlongs;
	public IReadOnlyList<byte> LastSentSystemBytes => this.lastSentSystemBytes;
	public IReadOnlyList<int> LastSentSystemPackedInts => this.lastSentSystemPackedInts;
	public IReadOnlyList<float> LastSentSystemFloats => this.lastSentSystemFloats;
	public IReadOnlyList<bool> LastSentSystemBools => this.lastSentSystemBools;
	public int StartRpcCallCount { get; private set; }

	public RoleTestContext()
	{
		this.previousLocalPlayerHelper = MockPlayerControlget_LocalPlayerHelper.Instance;
		this.previousAllPlayerControlsHelper = MockPlayerControlget_AllPlayerControlsHelper.Instance;
		this.previousClientHelper = MockAmongUsClientget_InstanceHelper.Instance;
		this.previousLobbyHelper = MockLobbyBehaviourget_InstanceHelper.Instance;
		this.previousGameDataHelper = MockGameDataget_InstanceHelper.Instance;
		this.previousShipStatusHelper = MockShipStatusget_InstanceHelper.Instance;
		this.previousMeetingHudHelper = MockMeetingHudget_InstanceHelper.Instance;
		this.previousExileControllerHelper = MockExileControllerget_InstanceHelper.Instance;
		this.previousGameOptionsManagerHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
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
		this.previousActionFloatImplicitHelper = Il2CppSystem.MockActionop_ImplicitHelper<float>.Instance;
		this.previousEffectsLerpHelper = MockEffectsLerpHelper.Instance;
		this.previousVector3OneHelper = MockVector3get_oneHelper.Instance;
		this.previousVector2NormalizedHelper = MockVector2get_normalizedHelper.Instance;
		this.previousPlayersOnlyMaskHelper = MockConstantsget_PlayersOnlyMaskHelper.Instance;
		this.previousShipAndObjectsMaskHelper = MockConstantsget_ShipAndObjectsMaskHelper.Instance;
		this.previousUsablesHelper = MockConstantsget_UsablesHelper.Instance;
		this.previousShouldPlaySfxHelper = MockConstantsShouldPlaySfxHelper.Instance;
		this.previousOverlapCircleAllHelper = MockPhysics2DOverlapCircleAllHelper.Instance;
		this.previousAnyNonTriggersBetweenHelper = MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance;
		this.previousRandomValueHelper = MockRandomget_valueHelper.Instance;
		this.previousCameraMainHelper = MockCameraget_mainHelper.Instance;
		this.previousCachedAudio = new Dictionary<Sound.Type, AudioClip>((Dictionary<Sound.Type, AudioClip>)cachedAudioField.GetValue(null)!);
		this.previousCachedBundles = new Dictionary<string, AssetBundle>((Dictionary<string, AssetBundle>)cachedBundleField.GetValue(null)!);
		this.previousShipState = shipStateField.GetValue(null);
		this.previousSystemManager = systemManagerInstanceField.GetValue(null) as IExtremeSystemTypeManager;
		this.previousCachedArrange = cachedArrangeField.GetValue(null);
		this.previousSpriteCache = spriteCacheField.GetValue(null);
		this.previousPrefabText = Prefab.Text;
		this.previousGameModeManager = gameModeInstanceField.GetValue(null);
		this.previousBodyGuardBlockMeetingKill = (bool)bodyGuardBlockMeetingKillField.GetValue(null)!;
		this.capturedGameModeAndBodyGuard = true;
		this.previousPluginInstance = ExtremeRolesPlugin.Instance;
		this.previousPluginConfig = this.previousPluginInstance?.Config;

		try
		{
			MockSetupHelper.SetupUnityCommonMocks();
			MockSetupHelper.SetupObjectImplicitHelpers();
			MockSetupHelper.SetupExtremeSystemTypeManagerMock();

			this.previousGameRoles.AddRange(ExtremeRoleManager.GameRole);
			this.capturedGameRoles = true;
			this.previousPlayerCache.AddRange(PlayerCache.AllPlayerControl);
			this.capturedPlayerCache = true;

			gameModeInstanceField.SetValue(null, null);
			ExtremeRoles.GameMode.ExtremeGameModeManager.Create(GameModes.Normal);
			ExtremeRoles.Roles.Solo.Crewmate.BodyGuard.ResetAllShild();
			bodyGuardBlockMeetingKillField.SetValue(null, true);

			ExtremeRoleManager.GameRole.Clear();
			PlayerOutLine.ClearCache();
			List<PlayerControl> cacheList = (List<PlayerControl>)playerCacheField.GetValue(null)!;
			cacheList.Clear();
			spriteCacheField.SetValue(null, null);

			Mock<MockVector3get_oneHelper> mockOne = new();
			mockOne.Setup(x => x.Invoke()).Returns(new Vector3(1f, 1f, 1f));
			MockVector3get_oneHelper.Instance = mockOne.Object;

			Mock<MockVector2get_normalizedHelper> mockNorm = new();
			mockNorm.Setup(x => x.Invoke(ref It.Ref<Vector2>.IsAny)).Returns((ref Vector2 v) =>
			{
				float len = MathF.Sqrt((v.x * v.x) + (v.y * v.y));
				return len > 1e-5f ? new Vector2(v.x / len, v.y / len) : new Vector2(0f, 0f);
			});
			MockVector2get_normalizedHelper.Instance = mockNorm.Object;

			Mock<MockConstantsget_PlayersOnlyMaskHelper> mockPlayersMask = new();
			mockPlayersMask.Setup(x => x.Invoke()).Returns(0);
			MockConstantsget_PlayersOnlyMaskHelper.Instance = mockPlayersMask.Object;

			Mock<MockConstantsget_ShipAndObjectsMaskHelper> mockShipMask = new();
			mockShipMask.Setup(x => x.Invoke()).Returns(0);
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = mockShipMask.Object;

			Mock<MockConstantsget_UsablesHelper> mockUsables = new();
			mockUsables.Setup(x => x.Invoke()).Returns(0);
			MockConstantsget_UsablesHelper.Instance = mockUsables.Object;

			Mock<MockConstantsShouldPlaySfxHelper> mockShouldPlaySfx = new();
			mockShouldPlaySfx.Setup(x => x.Invoke()).Returns(false);
			MockConstantsShouldPlaySfxHelper.Instance = mockShouldPlaySfx.Object;

			Mock<MockPhysics2DOverlapCircleAllHelper> mockOverlap = new();
			mockOverlap
				.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
				.Returns(new Il2CppReferenceArray<Collider2D>(IntPtr.Zero));
			MockPhysics2DOverlapCircleAllHelper.Instance = mockOverlap.Object;

			Mock<MockPhysicsHelpersAnyNonTriggersBetweenHelper> mockAnyNonTrig = new();
			mockAnyNonTrig
				.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
				.Returns(false);
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = mockAnyNonTrig.Object;

			Mock<MockRandomget_valueHelper> mockRandomVal = new();
			mockRandomVal.Setup(x => x.Invoke()).Returns(0.5f);
			MockRandomget_valueHelper.Instance = mockRandomVal.Object;

			ExtremeRolesPlugin plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
			MockSetupHelper.SetupMockConfig(plugin);
			this.tempConfigFilePath = plugin.Config?.ConfigFilePath;

			MockPlayerControlget_LocalPlayerHelper.Instance = null!;
			this.LocalPlayerMock = MockSetupHelper.SetupPlayerControlMocks();
			this.LocalPlayerInfoMock = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
			this.LocalPlayerTransformMock = new Mock<Transform>(IntPtr.Zero);
			this.LocalRoleBehaviourMock = new Mock<RoleBehaviour>(IntPtr.Zero);

			this.LocalRoleBehaviourMock.SetupGet(r => r.Blurb).Returns("CrewBlurb");
			this.LocalRoleBehaviourMock.SetupGet(r => r.Role).Returns(RoleTypes.Crewmate);
			this.LocalRoleBehaviourMock.SetupGet(r => r.TeamType).Returns(RoleTeamTypes.Crewmate);

			this.LocalPlayerTransformMock.SetupGet(t => t.position).Returns(new Vector3(0f, 0f, 0f));

			this.LocalPlayerInfoMock.SetupGet(d => d.PlayerId).Returns((byte)1);
			this.LocalPlayerInfoMock.SetupGet(d => d.PlayerName).Returns("LocalPlayer");
			this.LocalPlayerInfoMock.SetupGet(d => d.IsDead).Returns(false);
			this.LocalPlayerInfoMock.SetupGet(d => d.Disconnected).Returns(false);
			this.LocalPlayerInfoMock.SetupGet(d => d.Object).Returns(this.LocalPlayerMock.Object);
			this.LocalPlayerInfoMock.SetupGet(d => d.Role).Returns(this.LocalRoleBehaviourMock.Object);

			this.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)1);
			this.LocalPlayerMock.SetupGet(p => p.NetId).Returns((uint)10);
			this.LocalPlayerMock.SetupGet(p => p.CanMove).Returns(true);
			this.LocalPlayerMock.SetupGet(p => p.moveable).Returns(true);
			this.LocalPlayerMock.SetupProperty(p => p.killTimer);
			this.LocalPlayerMock.SetupGet(p => p.Data).Returns(this.LocalPlayerInfoMock.Object);
			this.LocalPlayerMock.SetupGet(p => p.transform).Returns(this.LocalPlayerTransformMock.Object);
			this.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));

			MockSetupHelper.SetupGameOptionsManagerMock();
			MockSetupHelper.SetupOptionManager();

			this.ClientMock = new Mock<AmongUsClient>(IntPtr.Zero);
			Mock<MockAmongUsClientget_InstanceHelper> mockClientHelper = new();
			mockClientHelper.Setup(h => h.Invoke()).Returns(this.ClientMock.Object);
			MockAmongUsClientget_InstanceHelper.Instance = mockClientHelper.Object;

			this.ClientMock.SetupGet(c => c.GameState).Returns(InnerNetClient.GameStates.Started);
			this.ClientMock.SetupGet(c => c.AmHost).Returns(true);
			this.ClientMock.SetupGet(c => c.AmClient).Returns(true);

			Mock<GameObject> mockNameTextGameObject = new(IntPtr.Zero);
			mockNameTextGameObject.SetupProperty(g => g.layer, 0);
			mockNameTextGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));
			Mock<Transform> mockNameTextTransform = new(IntPtr.Zero);
			mockNameTextTransform.SetupProperty(t => t.localPosition);
			mockNameTextTransform.SetupProperty(t => t.localScale);
			Mock<TextMeshPro> mockNameText = new(IntPtr.Zero);
			mockNameText.SetupProperty(t => t.color);
			mockNameText.SetupProperty(t => t.alignment);
			mockNameText.SetupProperty(t => t.text);
			mockNameText.SetupProperty(t => t.sortingLayerID, 0);
			mockNameText.SetupProperty(t => t.sortingOrder, 0);
			mockNameText.SetupProperty(t => t.enableAutoSizing, false);
			mockNameText.SetupProperty(t => t.enableWordWrapping, false);
			mockNameText.SetupProperty(t => t.fontStyle, FontStyles.Normal);
			mockNameText.SetupProperty(t => t.fontSize, 2.0f);
			mockNameText.SetupProperty(t => t.fontSizeMin, 2.0f);
			mockNameText.SetupProperty(t => t.fontSizeMax, 2.0f);
			mockNameText.SetupGet(t => t.gameObject).Returns(mockNameTextGameObject.Object);
			mockNameText.SetupGet(t => t.transform).Returns(mockNameTextTransform.Object);
			Mock<CosmeticsLayer> mockPrefabCosmetics = new(IntPtr.Zero);
			mockPrefabCosmetics.SetupGet(c => c.nameText).Returns(mockNameText.Object);
			Mock<PlayerControl> mockPlayerPrefab = new(IntPtr.Zero);
			mockPlayerPrefab.SetupGet(p => p.cosmetics).Returns(mockPrefabCosmetics.Object);
			this.ClientMock.SetupGet(c => c.PlayerPrefab).Returns(mockPlayerPrefab.Object);

			setupHazelRpcMocks();

			this.TranslationMock = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
			this.TranslationMock
				.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
				.Returns((string id, string defaultStr, Il2CppSystem.Object[] _) => !string.IsNullOrEmpty(defaultStr) ? defaultStr : id);
			this.TranslationMock
				.Setup(t => t.GetString(It.IsAny<SystemTypes>()))
				.Returns((SystemTypes room) => room.ToString());

			(this.HudMock, this.KillButtonMock, this.ButtonLabelTextMock, this.CrewmateLabelMaterialMock, this.PopUpBodyMock, this.SabotageSpriteMock) = setupHudAndPopUpMocks();

			SetMeetingHud(null);
			SetExileController(null);
			SetLobbyMode(false);
			SetupGameData(this.LocalPlayerInfoMock.Object);
			PlayerCache.AddPlayerControl(this.LocalPlayerMock.Object);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		try
		{
			this.typeFromPointerHook?.Dispose();
			this.typeFromPointerHook = null;

			for (int i = this.savedOptionSelections.Count - 1; i >= 0; i--)
			{
				var (option, selection) = this.savedOptionSelections[i];
				option.Selection = selection;
			}
			this.savedOptionSelections.Clear();
		}
		finally
		{
			if (this.capturedGameRoles)
			{
				ExtremeRoleManager.GameRole.Clear();
				PlayerOutLine.ClearCache();
				foreach (var (key, value) in this.previousGameRoles)
				{
					ExtremeRoleManager.GameRole[key] = value;
				}
			}
			if (this.capturedGameModeAndBodyGuard)
			{
				ExtremeRoles.Roles.Solo.Crewmate.BodyGuard.ResetAllShild();
				bodyGuardBlockMeetingKillField.SetValue(null, this.previousBodyGuardBlockMeetingKill);
				gameModeInstanceField.SetValue(null, this.previousGameModeManager);
			}

			if (this.capturedPlayerCache)
			{
				List<PlayerControl> cacheList = (List<PlayerControl>)playerCacheField.GetValue(null)!;
				cacheList.Clear();
				cacheList.AddRange(this.previousPlayerCache);
			}

			systemManagerInstanceField.SetValue(null, this.previousSystemManager);
			cachedArrangeField.SetValue(null, this.previousCachedArrange);
			spriteCacheField.SetValue(null, this.previousSpriteCache);
			Prefab.Text = this.previousPrefabText;

			MockPlayerControlget_LocalPlayerHelper.Instance = this.previousLocalPlayerHelper!;
			MockPlayerControlget_AllPlayerControlsHelper.Instance = this.previousAllPlayerControlsHelper!;
			MockAmongUsClientget_InstanceHelper.Instance = this.previousClientHelper!;
			MockLobbyBehaviourget_InstanceHelper.Instance = this.previousLobbyHelper!;
			MockGameDataget_InstanceHelper.Instance = this.previousGameDataHelper!;
			MockShipStatusget_InstanceHelper.Instance = this.previousShipStatusHelper!;
			MockMeetingHudget_InstanceHelper.Instance = this.previousMeetingHudHelper!;
			MockExileControllerget_InstanceHelper.Instance = this.previousExileControllerHelper!;
			MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsManagerHelper!;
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
			Il2CppSystem.MockActionop_ImplicitHelper<float>.Instance = this.previousActionFloatImplicitHelper!;
			MockEffectsLerpHelper.Instance = this.previousEffectsLerpHelper!;
			MockVector3get_oneHelper.Instance = this.previousVector3OneHelper!;
			MockVector2get_normalizedHelper.Instance = this.previousVector2NormalizedHelper!;
			MockConstantsget_PlayersOnlyMaskHelper.Instance = this.previousPlayersOnlyMaskHelper!;
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = this.previousShipAndObjectsMaskHelper!;
			MockConstantsget_UsablesHelper.Instance = this.previousUsablesHelper!;
			MockConstantsShouldPlaySfxHelper.Instance = this.previousShouldPlaySfxHelper!;
			MockPhysics2DOverlapCircleAllHelper.Instance = this.previousOverlapCircleAllHelper!;
			MockPhysicsHelpersAnyNonTriggersBetweenHelper.Instance = this.previousAnyNonTriggersBetweenHelper!;
			MockRandomget_valueHelper.Instance = this.previousRandomValueHelper!;
			MockCameraget_mainHelper.Instance = this.previousCameraMainHelper!;

			Dictionary<Sound.Type, AudioClip> audioDict = (Dictionary<Sound.Type, AudioClip>)cachedAudioField.GetValue(null)!;
			audioDict.Clear();
			foreach (var (k, v) in this.previousCachedAudio)
			{
				audioDict[k] = v;
			}

			Dictionary<string, AssetBundle> bundleDict = (Dictionary<string, AssetBundle>)cachedBundleField.GetValue(null)!;
			bundleDict.Clear();
			foreach (var (k, v) in this.previousCachedBundles)
			{
				bundleDict[k] = v;
			}

			shipStateField.SetValue(null, this.previousShipState);
			if (this.arrowTemplateModified)
			{
				arrowTemplateField.SetValue(null, this.previousArrowTemplate);
			}

			if (this.previousPluginInstance is not null && this.previousPluginConfig is not null)
			{
				FieldInfo? configField = typeof(BepInEx.Unity.IL2CPP.BasePlugin)
					.GetField("<Config>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
				configField?.SetValue(this.previousPluginInstance, this.previousPluginConfig);
			}

			if (!string.IsNullOrEmpty(this.tempConfigFilePath) && System.IO.File.Exists(this.tempConfigFilePath))
			{
				try
				{
					System.IO.File.Delete(this.tempConfigFilePath);
				}
				catch
				{
					// Ignore temp file cleanup errors in test teardown
				}
			}
		}
	}

	public void SetLobbyMode(bool isLobby)
	{
		if (isLobby)
		{
			this.ClientMock.SetupGet(c => c.GameState).Returns(InnerNetClient.GameStates.NotJoined);
			Mock<LobbyBehaviour> mockLobby = new(IntPtr.Zero);
			Mock<MockLobbyBehaviourget_InstanceHelper> mockLobbyHelper = new();
			mockLobbyHelper.Setup(x => x.Invoke()).Returns(mockLobby.Object);
			MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;
		}
		else
		{
			this.ClientMock.SetupGet(c => c.GameState).Returns(InnerNetClient.GameStates.Started);
			Mock<MockLobbyBehaviourget_InstanceHelper> mockLobbyHelper = new();
			mockLobbyHelper.Setup(x => x.Invoke()).Returns((LobbyBehaviour)null!);
			MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyHelper.Object;
		}
	}

	public void SetProgressState(GameProgressSystem.Progress state)
	{
		ExtremeSystemTypeManager.Instance.CreateOrGet<GameProgressSystem>(ExtremeSystemType.GameProgress);
		GameProgressSystem.Current = GameProgressSystem.Progress.RoleSetUpEnd;
		GameProgressSystem.Current = state;
	}

	public void SetShipStatus(ShipStatus? ship)
	{
		Mock<MockShipStatusget_InstanceHelper> helper = new();
		helper.Setup(x => x.Invoke()).Returns(ship!);
		MockShipStatusget_InstanceHelper.Instance = helper.Object;
	}

	public void SetMeetingHud(MeetingHud? meetingHud)
	{
		Mock<MockMeetingHudget_InstanceHelper> helper = new();
		helper.Setup(x => x.Invoke()).Returns(meetingHud!);
		MockMeetingHudget_InstanceHelper.Instance = helper.Object;
	}

	public void SetExileController(ExileController? exileController)
	{
		Mock<MockExileControllerget_InstanceHelper> helper = new();
		helper.Setup(x => x.Invoke()).Returns(exileController!);
		MockExileControllerget_InstanceHelper.Instance = helper.Object;
	}

	public Mock<Sprite> AddCachedSprite(string path)
	{
		return AddCachedSprite(path, 115f);
	}

	public Mock<Sprite> AddCachedSprite(string path, float pixelsPerUnit)
	{
		Mock<Sprite> spriteMock = new(IntPtr.Zero);
		LruCache<string, Sprite>.Add($"{path}{pixelsPerUnit}", spriteMock.Object);
		return spriteMock;
	}

	public Mock<AudioClip> AddCachedAudio(Sound.Type type)
	{
		Dictionary<Sound.Type, AudioClip> dict = (Dictionary<Sound.Type, AudioClip>)cachedAudioField.GetValue(null)!;
		Mock<AudioClip> clipMock = new(IntPtr.Zero);
		dict[type] = clipMock.Object;
		return clipMock;
	}

	public Mock<AssetBundle> AddCachedAssetBundle(string bundleName, UnityEngine.Object defaultAsset)
	{
		ensureTypeFromPointerHook();
		Mock<AssetBundle> bundleMock = new(IntPtr.Zero);
		bundleMock
			.Setup(b => b.LoadAsset(It.IsAny<string>(), It.IsAny<Il2CppSystem.Type>()))
			.Returns(defaultAsset);
		Dictionary<string, AssetBundle> dict = (Dictionary<string, AssetBundle>)cachedBundleField.GetValue(null)!;
		dict[bundleName] = bundleMock.Object;
		return bundleMock;
	}

	public Mock<Sprite> AddCachedRoleSpriteBundle<W>(W id) where W : Enum
	{
		Mock<Sprite> spriteMock = new(IntPtr.Zero);
		AddCachedAssetBundle(ObjectPath.GetRoleAssetPath(id), spriteMock.Object);
		return spriteMock;
	}

	public void AddCachedBundleAsset(string bundleName, string objName, UnityEngine.Object asset)
	{
		ensureTypeFromPointerHook();
		if (!this.bundleAssetMaps.TryGetValue(bundleName, out Dictionary<string, UnityEngine.Object>? map))
		{
			map = [];
			this.bundleAssetMaps[bundleName] = map;
			Mock<AssetBundle> bundleMock = new(IntPtr.Zero);
			bundleMock
				.Setup(b => b.LoadAsset(It.IsAny<string>(), It.IsAny<Il2CppSystem.Type>()))
				.Returns((string name, Il2CppSystem.Type _) =>
				{
					if (map.TryGetValue(name, out UnityEngine.Object? found))
					{
						return found;
					}
					return null!;
				});
			Dictionary<string, AssetBundle> dict = (Dictionary<string, AssetBundle>)cachedBundleField.GetValue(null)!;
			dict[bundleName] = bundleMock.Object;
		}
		map[objName] = asset;
	}

	private void ensureTypeFromPointerHook()
	{
		if (this.typeFromPointerHook is not null)
		{
			return;
		}

		Mock<Il2CppSystem.Type> typeMock = new(IntPtr.Zero);
		this.typeFromPointerHook = new Hook(
			typeFromPointerMethod,
			new TypeFromPointerInternalHook((orig, classPointer, typeName, throwOnFailure) =>
			{
				return typeMock.Object;
			}));
	}

	public void SetOptionSelection<T>(IOptionLoader loader, T optionKey, int selection) where T : struct, Enum
	{
		if (!loader.TryGet(optionKey, out IOption? option) || option is null)
		{
			throw new InvalidOperationException($"Option key '{optionKey}' was not found in loader.");
		}
		this.savedOptionSelections.Add((option, option.Selection));
		option.Selection = selection;
	}

	public Mock<ArrowBehaviour> SetupArrowTemplate()
	{
		if (!this.arrowTemplateModified)
		{
			this.previousArrowTemplate = arrowTemplateField.GetValue(null) as ArrowBehaviour;
			this.arrowTemplateModified = true;
		}
		Mock<GameObject> goMock = new(IntPtr.Zero);
		goMock.Setup(g => g.SetActive(It.IsAny<bool>()));
		Mock<Transform> transMock = new(IntPtr.Zero);
		goMock.SetupGet(g => g.transform).Returns(transMock.Object);
		Mock<SpriteRenderer> imageMock = new(IntPtr.Zero);
		imageMock.SetupProperty(s => s.color);
		Mock<ArrowBehaviour> arrowMock = new(IntPtr.Zero);
		arrowMock.SetupGet(a => a.gameObject).Returns(goMock.Object);
		arrowMock.SetupGet(a => a.image).Returns(imageMock.Object);
		arrowMock.SetupProperty(a => a.MaxScale);
		arrowMock.SetupProperty(a => a.target);
		arrowTemplateField.SetValue(null, arrowMock.Object);
		return arrowMock;
	}

	public ExtremeRoles.Module.ExtremeShipStatus.ExtremeShipStatus EnsureShipState()
	{
		ExtremeRoles.Module.ExtremeShipStatus.ExtremeShipStatus state = new();
		shipStateField.SetValue(null, state);
		return state;
	}

	public void SetAllPlayerControls(params PlayerControl[] players)
	{
		Mock<Il2CppSystem.Collections.Generic.List<PlayerControl>> listMock = CreateIl2CppListMock(players);
		Mock<MockPlayerControlget_AllPlayerControlsHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(listMock.Object);
		MockPlayerControlget_AllPlayerControlsHelper.Instance = helper.Object;
	}

	public Mock<GameData> SetupGameData(params NetworkedPlayerInfo[] players)
	{
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo>> listMock = CreateIl2CppListMock(players);

		Mock<GameData> gameDataMock = new(IntPtr.Zero);
		gameDataMock.SetupGet(g => g.AllPlayers).Returns(listMock.Object);
		gameDataMock
			.Setup(g => g.GetPlayerById(It.IsAny<byte>()))
			.Returns((byte id) =>
			{
				foreach (NetworkedPlayerInfo info in players)
				{
					if (info.PlayerId == id)
					{
						return info;
					}
				}
				return null!;
			});

		Mock<MockGameDataget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(gameDataMock.Object);
		MockGameDataget_InstanceHelper.Instance = helper.Object;
		return gameDataMock;
	}

	public static Mock<Il2CppSystem.Collections.Generic.List<T>> CreateIl2CppListMock<T>(params T[] items)
	{
		Mock<Il2CppSystem.Collections.Generic.List<T>> listMock = new(IntPtr.Zero);
		listMock.SetupGet(l => l.Count).Returns(items.Length);
		for (int i = 0; i < items.Length; i++)
		{
			int index = i;
			listMock.Setup(l => l[index]).Returns(items[index]);
		}

		listMock.Setup(l => l.GetEnumerator()).Returns(() =>
		{
			int enumeratorIndex = -1;
			Mock<Il2CppSystem.Collections.Generic.List<T>.Enumerator> enumMock = new(IntPtr.Zero);
			enumMock.Setup(e => e.MoveNext()).Returns(() =>
			{
				enumeratorIndex++;
				return enumeratorIndex < items.Length;
			});
			enumMock.SetupGet(e => e.Current).Returns(() => items[enumeratorIndex]);
			return enumMock.Object;
		});

		return listMock;
	}

	public void ClearButtonSetActiveCalls()
	{
		this.buttonSetActiveCalls.Clear();
	}

	public void ResetRpcBuffers()
	{
		this.writtenBytes.Clear();
		this.writtenPackedInts.Clear();
		this.writtenFloats.Clear();
		this.writtenBools.Clear();
		this.writtenStrings.Clear();
		this.writtenUlongs.Clear();
		this.lastSentSystemBytes.Clear();
		this.lastSentSystemPackedInts.Clear();
		this.lastSentSystemFloats.Clear();
		this.lastSentSystemBools.Clear();
		this.StartRpcCallCount = 0;
	}

	public static (Mock<PlayerControl> playerMock, Mock<NetworkedPlayerInfo> infoMock) CreatePlayerMock(
		byte playerId,
		string playerName,
		Vector3 position,
		bool isDead,
		bool disconnected)
	{
		Mock<Transform> transformMock = new(IntPtr.Zero);
		transformMock.SetupGet(t => t.position).Returns(position);

		Mock<PlayerControl> playerMock = new(IntPtr.Zero);
		Mock<NetworkedPlayerInfo> infoMock = new(IntPtr.Zero);

		infoMock.SetupGet(d => d.PlayerId).Returns(playerId);
		infoMock.SetupGet(d => d.PlayerName).Returns(playerName);
		infoMock.SetupGet(d => d.IsDead).Returns(isDead);
		infoMock.SetupGet(d => d.Disconnected).Returns(disconnected);
		infoMock.SetupGet(d => d.Object).Returns(playerMock.Object);

		playerMock.SetupGet(p => p.PlayerId).Returns(playerId);
		playerMock.SetupGet(p => p.NetId).Returns((uint)(100 + playerId));
		playerMock.SetupGet(p => p.CanMove).Returns(true);
		playerMock.SetupGet(p => p.moveable).Returns(true);
		playerMock.SetupGet(p => p.Data).Returns(infoMock.Object);
		playerMock.SetupGet(p => p.transform).Returns(transformMock.Object);
		playerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(position.x, position.y));
		Mock<GameObject> goMock = new(IntPtr.Zero);
		PlayerOutLine outLine = new(IntPtr.Zero);
		goMock.Setup(g => g.TryGetComponent<PlayerOutLine>(out It.Ref<PlayerOutLine>.IsAny))
			.Returns((out PlayerOutLine comp) =>
			{
				comp = outLine;
				return true;
			});
		playerMock.SetupGet(p => p.gameObject).Returns(goMock.Object);

		return (playerMock, infoMock);
	}

	public static PlayerControl CreatePlayerWithTasks(byte playerId, int completedCount, int totalCount, bool isDead, bool disconnected)
	{
		var (playerMock, infoMock) = CreatePlayerMock(playerId, $"Player{playerId}", new Vector3(0f, 0f, 0f), isDead, disconnected);

		List<NetworkedPlayerInfo.TaskInfo> tasks = [];
		for (int i = 0; i < totalCount; i++)
		{
			int index = i;
			Mock<NetworkedPlayerInfo.TaskInfo> taskMock = new(IntPtr.Zero);
			taskMock.SetupGet(t => t.Complete).Returns(index < completedCount);
			tasks.Add(taskMock.Object);
		}
		Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>> taskListMock = CreateIl2CppListMock([.. tasks]);

		infoMock.SetupGet(d => d.Tasks).Returns(taskListMock.Object);
		playerMock.SetupGet(p => p.myTasks).Returns(new Mock<Il2CppSystem.Collections.Generic.List<PlayerTask>>(IntPtr.Zero).Object);
		return playerMock.Object;
	}

	private void setupHazelRpcMocks()
	{
		Mock<MessageWriter> mockWriter = new(IntPtr.Zero);
		mockWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.writtenBytes.Add(b));
		mockWriter.Setup(w => w.Write(It.IsAny<bool>())).Callback((bool b) => this.writtenBools.Add(b));
		mockWriter.Setup(w => w.Write(It.IsAny<float>())).Callback((float f) => this.writtenFloats.Add(f));
		mockWriter.Setup(w => w.Write(It.IsAny<string>())).Callback((string s) => this.writtenStrings.Add(s));
		mockWriter.Setup(w => w.Write(It.IsAny<ulong>())).Callback((ulong u) => this.writtenUlongs.Add(u));
		mockWriter.Setup(w => w.WritePacked(It.IsAny<int>())).Callback((int v) => this.writtenPackedInts.Add(v));
		mockWriter.Setup(w => w.ToByteArray(It.IsAny<bool>())).Returns(() =>
		{
			this.lastSentSystemBytes.Clear();
			this.lastSentSystemBytes.AddRange(this.writtenBytes);
			this.lastSentSystemPackedInts.Clear();
			this.lastSentSystemPackedInts.AddRange(this.writtenPackedInts);
			this.lastSentSystemFloats.Clear();
			this.lastSentSystemFloats.AddRange(this.writtenFloats);
			this.lastSentSystemBools.Clear();
			this.lastSentSystemBools.AddRange(this.writtenBools);
			return new Mock<Il2CppStructArray<byte>>(IntPtr.Zero).Object;
		});

		this.ClientMock
			.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Callback(() => this.StartRpcCallCount++)
			.Returns(mockWriter.Object);

		Mock<MockMessageWriterGetHelper> mockWriterGet = new();
		mockWriterGet.Setup(g => g.Invoke(It.IsAny<SendOption>())).Returns(() =>
		{
			this.writtenBytes.Clear();
			this.writtenPackedInts.Clear();
			this.writtenFloats.Clear();
			this.writtenBools.Clear();
			this.writtenStrings.Clear();
			this.writtenUlongs.Clear();
			return mockWriter.Object;
		});
		MockMessageWriterGetHelper.Instance = mockWriterGet.Object;

		Mock<MockMessageReaderGetHelper> mockReaderGet = new();
		mockReaderGet.Setup(g => g.Invoke(It.IsAny<Il2CppStructArray<byte>>())).Returns(() =>
		{
			Mock<MessageReader> mockReader = new();
			byte[] byteSnapshot = [.. this.writtenBytes];
			int[] intSnapshot = [.. this.writtenPackedInts];
			float[] floatSnapshot = [.. this.writtenFloats];
			bool[] boolSnapshot = [.. this.writtenBools];
			string[] stringSnapshot = [.. this.writtenStrings];
			ulong[] ulongSnapshot = [.. this.writtenUlongs];
			this.writtenBytes.Clear();
			this.writtenPackedInts.Clear();
			this.writtenFloats.Clear();
			this.writtenBools.Clear();
			this.writtenStrings.Clear();
			this.writtenUlongs.Clear();

			var byteSeq = mockReader.SetupSequence(r => r.ReadByte());
			foreach (byte v in byteSnapshot)
			{
				byteSeq.Returns(v);
			}
			var intSeq = mockReader.SetupSequence(r => r.ReadPackedInt32());
			foreach (int v in intSnapshot)
			{
				intSeq.Returns(v);
			}
			var floatSeq = mockReader.SetupSequence(r => r.ReadSingle());
			foreach (float v in floatSnapshot)
			{
				floatSeq.Returns(v);
			}
			var boolSeq = mockReader.SetupSequence(r => r.ReadBoolean());
			foreach (bool v in boolSnapshot)
			{
				boolSeq.Returns(v);
			}
			var stringSeq = mockReader.SetupSequence(r => r.ReadString());
			foreach (string v in stringSnapshot)
			{
				stringSeq.Returns(v);
			}
			var ulongSeq = mockReader.SetupSequence(r => r.ReadUInt64());
			foreach (ulong v in ulongSnapshot)
			{
				ulongSeq.Returns(v);
			}

			return mockReader.Object;
		});
		MockMessageReaderGetHelper.Instance = mockReaderGet.Object;

		Mock<MockMessageExtensionsWriteNetObjectHelper> mockWriteNetObj = new();
		mockWriteNetObj.Setup(w => w.Invoke(It.IsAny<MessageWriter>(), It.IsAny<InnerNetObject>()));
		MockMessageExtensionsWriteNetObjectHelper.Instance = mockWriteNetObj.Object;
	}

	private (
		Mock<HudManager> hud,
		Mock<KillButton> killButton,
		Mock<TextMeshPro> labelText,
		Mock<Material> crewMaterial,
		Mock<TextMeshPro> popUpBody,
		Mock<Sprite> sabotageSprite) setupHudAndPopUpMocks()
	{
		Mock<GameObject> mockButtonGameObject = new(IntPtr.Zero);
		mockButtonGameObject.Setup(g => g.SetActive(It.IsAny<bool>())).Callback((bool active) =>
		{
			this.buttonSetActiveCalls.Add(active);
		});

		Mock<GameObject> mockCoolTextGameObject = new(IntPtr.Zero);
		mockCoolTextGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));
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
		mockInstantiate7
			.Setup(x => x.Invoke(It.IsAny<ArrowBehaviour>()))
			.Returns((ArrowBehaviour a) => a);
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

		Mock<Il2CppSystem.MockActionop_ImplicitHelper<float>> mockActionFloatImplicit = new();
		mockActionFloatImplicit
			.Setup(x => x.Invoke(It.IsAny<Action<float>>()))
			.Returns((Action<float> act) => act != null ? new Il2CppSystem.Action<float>(IntPtr.Zero) : null!);
		Il2CppSystem.MockActionop_ImplicitHelper<float>.Instance = mockActionFloatImplicit.Object;

		Mock<MockEffectsLerpHelper> mockEffectsLerp = new();
		mockEffectsLerp
			.Setup(x => x.Invoke(It.IsAny<float>(), It.IsAny<Il2CppSystem.Action<float>>()))
			.Returns((Il2CppSystem.Collections.IEnumerator)null!);
		MockEffectsLerpHelper.Instance = mockEffectsLerp.Object;

		return (hudMock, mockKillButton, mockLabelText, mockCrewMaterial, mockPopUpBody, mockSabotageSprite);
	}
}
