using AmongUs.GameOptions;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExtremeRoles.Compat;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Performance.Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ExtremeRoles.UnitTest;

public static class MockSetupHelper
{
	// UnityEngineの共通Mock
	// ここにAmongUsのMockは追加しないスコープ違い
    public static void SetupUnityCommonMocks()
    {
        SetupColorHelpers();
        SetupMathfHelpers();
        SetupUnityObjectOperators();
        SetupVector2Helpers();
        SetupVector3Helpers();
        SetupTimeHelpers();
        SetupRandomHelpers();
        SetupGameObjectExtensionsHelpers();
        SetupPaletteHelpers();
    }

    public static void SetupSecurityLogHelpers()
    {
        if (MockSecurityLogEntryCtorHelper.Instance == null)
        {
            var mockCtor = new Mock<MockSecurityLogEntryCtorHelper>();
            MockSecurityLogEntryCtorHelper.Instance = mockCtor.Object;
        }
    }

    public static void SetupGameObjectExtensionsHelpers()
    {
        if (MockGameObjectExtensionsSetLocalXHelper.Instance == null)
        {
            var mockSetLocalX = new Mock<MockGameObjectExtensionsSetLocalXHelper>();
            mockSetLocalX.Setup(x => x.Invoke(It.IsAny<Transform>(), It.IsAny<float>()))
                .Callback((Transform t, float x) =>
                {
                    if (t != null)
                    {
                        var pos = t.localPosition;
                        t.localPosition = new Vector3(x, pos.y, pos.z);
                    }
                });
            MockGameObjectExtensionsSetLocalXHelper.Instance = mockSetLocalX.Object;
        }

        if (MockGameObjectExtensionsSetLocalYHelper.Instance == null)
        {
            var mockSetLocalY = new Mock<MockGameObjectExtensionsSetLocalYHelper>();
            mockSetLocalY.Setup(x => x.Invoke(It.IsAny<Transform>(), It.IsAny<float>()))
                .Callback((Transform t, float y) =>
                {
                    if (t != null)
                    {
                        var pos = t.localPosition;
                        t.localPosition = new Vector3(pos.x, y, pos.z);
                    }
                });
            MockGameObjectExtensionsSetLocalYHelper.Instance = mockSetLocalY.Object;
        }

        if (MockGameObjectExtensionsSetLocalZHelper.Instance == null)
        {
            var mockSetLocalZ = new Mock<MockGameObjectExtensionsSetLocalZHelper>();
            mockSetLocalZ.Setup(x => x.Invoke(It.IsAny<Transform>(), It.IsAny<float>()))
                .Callback((Transform t, float z) =>
                {
                    if (t != null)
                    {
                        var pos = t.localPosition;
                        t.localPosition = new Vector3(pos.x, pos.y, z);
                    }
                });
            MockGameObjectExtensionsSetLocalZHelper.Instance = mockSetLocalZ.Object;
        }
    }

    public static void SetupAprilFoolsHelpers()
    {
        var mockAprilFools = new Mock<MockAprilFoolsModeget_IsAprilFoolsModeToggledOnHelper>();
        mockAprilFools.Setup(x => x.Invoke()).Returns(false);
        MockAprilFoolsModeget_IsAprilFoolsModeToggledOnHelper.Instance = mockAprilFools.Object;

        var mockLong = new Mock<MockAprilFoolsModeShouldLongAroundHelper>();
        mockLong.Setup(x => x.Invoke()).Returns(false);
        MockAprilFoolsModeShouldLongAroundHelper.Instance = mockLong.Object;

        var mockHorse = new Mock<MockAprilFoolsModeShouldHorseAroundHelper>();
        mockHorse.Setup(x => x.Invoke()).Returns(false);
        MockAprilFoolsModeShouldHorseAroundHelper.Instance = mockHorse.Object;
    }

    public static void SetupOptionManager()
    {
        SetupPaletteHelpers();
        SetupCompatModManager();
        SetupAmongUsClientMock();
        SetupLobbyMock();
        if (ClientOption.Instance == null || !OptionManager.Instance.TryGetCategory(OptionTab.GeneralTab, (int)OptionCreator.CommonOption.RandomOption, out _))
        {
            var plugin = SetupMockExtremeRolePlugin();
            SetupMockConfig(plugin);
            SetupGameOptionsManagerMock();
            OptionCreator.Create();
        }
    }

    public static void SetupGameOptionsManagerMock()
    {
        if (MockGameOptionsManagerget_InstanceHelper.Instance == null ||
            GameOptionsManager.Instance == null ||
            GameOptionsManager.Instance.CurrentGameOptions == null)
        {
            var mockGameOptions = new Mock<IGameOptions>(IntPtr.Zero);
            var mockGameOptionsManager = new Mock<GameOptionsManager>(IntPtr.Zero);
            mockGameOptionsManager.SetupGet(g => g.CurrentGameOptions).Returns(mockGameOptions.Object);

            var mockOptionsMgrHelper = new Mock<MockGameOptionsManagerget_InstanceHelper>();
            mockOptionsMgrHelper.Setup(h => h.Invoke()).Returns(mockGameOptionsManager.Object);
            MockGameOptionsManagerget_InstanceHelper.Instance = mockOptionsMgrHelper.Object;
        }
    }

    public static void SetupJsonHelpers()
    {
        if (Newtonsoft.Json.Linq.MockJObjectParseHelper.Instance == null)
        {
            var mock = new Mock<Newtonsoft.Json.Linq.MockJObjectParseHelper>();
            mock.Setup(h => h.Invoke(It.IsAny<string>())).Returns((string json) =>
            {
                var mockJObj = new Mock<Newtonsoft.Json.Linq.JObject>(IntPtr.Zero);
                return mockJObj.Object;
            });
            Newtonsoft.Json.Linq.MockJObjectParseHelper.Instance = mock.Object;
        }
    }

    public static void SetupRandomHelpers()
    {
        if (UnityEngine.MockRandomRandomRangeIntHelper.Instance == null)
        {
            var mock = new Mock<UnityEngine.MockRandomRandomRangeIntHelper>();
            mock.Setup(h => h.Invoke(It.IsAny<int>(), It.IsAny<int>())).Returns((int min, int max) => min);
            UnityEngine.MockRandomRandomRangeIntHelper.Instance = mock.Object;
        }

        if (UnityEngine.MockRandomRandomRangeHelper.Instance == null)
        {
            var mock = new Mock<UnityEngine.MockRandomRandomRangeHelper>();
            mock.Setup(h => h.Invoke(It.IsAny<int>(), It.IsAny<int>())).Returns((int min, int max) => min);
            UnityEngine.MockRandomRandomRangeHelper.Instance = mock.Object;
        }

        if (UnityEngine.MockRandomRandomRangeHelper2.Instance == null)
        {
            var mock = new Mock<UnityEngine.MockRandomRandomRangeHelper2>();
            mock.Setup(h => h.Invoke(It.IsAny<int>(), It.IsAny<int>())).Returns((int min, int max) => min);
            UnityEngine.MockRandomRandomRangeHelper2.Instance = mock.Object;
        }

        if (UnityEngine.MockRandomRangeHelper.Instance == null)
        {
            var mock = new Mock<UnityEngine.MockRandomRangeHelper>();
            mock.Setup(h => h.Invoke(It.IsAny<int>(), It.IsAny<int>())).Returns((int min, int max) => min);
            UnityEngine.MockRandomRangeHelper.Instance = mock.Object;
        }

        if (UnityEngine.MockRandomRangeHelper2.Instance == null)
        {
            var mock = new Mock<UnityEngine.MockRandomRangeHelper2>();
            mock.Setup(h => h.Invoke(It.IsAny<int>(), It.IsAny<int>())).Returns((int min, int max) => min);
            UnityEngine.MockRandomRangeHelper2.Instance = mock.Object;
        }
    }

    public static void SetupVector3Helpers()
    {
        if (UnityEngine.MockVector3CtorHelper.Instance == null)
        {
            var mockCtor = new Mock<UnityEngine.MockVector3CtorHelper>();
            mockCtor.Setup(c => c.Invoke(ref It.Ref<Vector3>.IsAny, It.IsAny<float>(), It.IsAny<float>(), It.IsAny<float>()))
                .Callback((ref Vector3 v, float x, float y, float z) =>
                {
                    v.x = x;
                    v.y = y;
                    v.z = z;
                });
            UnityEngine.MockVector3CtorHelper.Instance = mockCtor.Object;
        }

        if (UnityEngine.MockVector3CtorHelper2.Instance == null)
        {
            var mockCtor2 = new Mock<UnityEngine.MockVector3CtorHelper2>();
            mockCtor2.Setup(c => c.Invoke(ref It.Ref<Vector3>.IsAny, It.IsAny<float>(), It.IsAny<float>()))
                .Callback((ref Vector3 v, float x, float y) =>
                {
                    v.x = x;
                    v.y = y;
                    v.z = 0f;
                });
            UnityEngine.MockVector3CtorHelper2.Instance = mockCtor2.Object;
        }

        if (MockVector3get_upHelper.Instance == null)
        {
            var mockUp = new Mock<MockVector3get_upHelper>();
            mockUp.Setup(x => x.Invoke()).Returns(new Vector3(0f, 1f, 0f));
            MockVector3get_upHelper.Instance = mockUp.Object;
        }

        if (MockVector3get_zeroHelper.Instance == null)
        {
            var mockZero = new Mock<MockVector3get_zeroHelper>();
            mockZero.Setup(x => x.Invoke()).Returns(new Vector3(0f, 0f, 0f));
            MockVector3get_zeroHelper.Instance = mockZero.Object;
        }

        if (MockVector3op_AdditionHelper.Instance == null)
        {
            var mockAdd = new Mock<MockVector3op_AdditionHelper>();
            mockAdd.Setup(x => x.Invoke(It.IsAny<Vector3>(), It.IsAny<Vector3>()))
                .Returns((Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z));
            MockVector3op_AdditionHelper.Instance = mockAdd.Object;
        }

        if (MockVector3op_MultiplyHelper.Instance == null)
        {
            var mockMult = new Mock<MockVector3op_MultiplyHelper>();
            mockMult.Setup(x => x.Invoke(It.IsAny<Vector3>(), It.IsAny<float>()))
                .Returns((Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d));
            MockVector3op_MultiplyHelper.Instance = mockMult.Object;
        }

        if (MockVector3op_SubtractionHelper.Instance == null)
        {
            var mockSub = new Mock<MockVector3op_SubtractionHelper>();
            mockSub.Setup(x => x.Invoke(It.IsAny<Vector3>(), It.IsAny<Vector3>()))
                .Returns((Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z));
            MockVector3op_SubtractionHelper.Instance = mockSub.Object;
        }

        if (MockVector3MagnitudeHelper.Instance == null)
        {
            var mockMag = new Mock<MockVector3MagnitudeHelper>();
            mockMag.Setup(x => x.Invoke(It.IsAny<Vector3>()))
                .Returns((Vector3 v) => MathF.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z));
            MockVector3MagnitudeHelper.Instance = mockMag.Object;
        }

        if (MockVector3SqrMagnitudeHelper.Instance == null)
        {
            var mockSqrMag = new Mock<MockVector3SqrMagnitudeHelper>();
            mockSqrMag.Setup(x => x.Invoke(It.IsAny<Vector3>()))
                .Returns((Vector3 v) => v.x * v.x + v.y * v.y + v.z * v.z);
            MockVector3SqrMagnitudeHelper.Instance = mockSqrMag.Object;
        }

        if (MockVector3get_sqrMagnitudeHelper.Instance == null)
        {
            var mockGetSqrMag = new Mock<MockVector3get_sqrMagnitudeHelper>();
            mockGetSqrMag.Setup(x => x.Invoke(ref It.Ref<Vector3>.IsAny))
                .Returns((ref Vector3 v) => v.x * v.x + v.y * v.y + v.z * v.z);
            MockVector3get_sqrMagnitudeHelper.Instance = mockGetSqrMag.Object;
        }

        if (MockVector3DistanceHelper.Instance == null)
        {
            var mockDist = new Mock<MockVector3DistanceHelper>();
            mockDist.Setup(x => x.Invoke(It.IsAny<Vector3>(), It.IsAny<Vector3>()))
                .Returns((Vector3 a, Vector3 b) =>
                {
                    float dx = a.x - b.x;
                    float dy = a.y - b.y;
                    float dz = a.z - b.z;
                    return MathF.Sqrt(dx * dx + dy * dy + dz * dz);
                });
            MockVector3DistanceHelper.Instance = mockDist.Object;
        }
    }

    public static void SetupObjectImplicitHelpers()
    {
        InnerNet.MockPlayerIdop_ImplicitHelper.Instance ??= new Mock<InnerNet.MockPlayerIdop_ImplicitHelper>().Object;
        InnerNet.MockPlayerIdop_ImplicitHelper2.Instance ??= new Mock<InnerNet.MockPlayerIdop_ImplicitHelper2>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper2.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper2>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper3.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper3>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper4.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper4>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper5.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper5>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper6.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper6>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper7.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper7>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper8.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper8>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper9.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper9>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper10.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper10>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper11.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper11>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper12.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper12>().Object;
        Il2CppSystem.MockObjectop_ImplicitHelper13.Instance ??= new Mock<Il2CppSystem.MockObjectop_ImplicitHelper13>().Object;
    }

    public static void SetupPlayerVoteAreaMocks()
    {
        if (MockPlayerVoteAreaget_MissedVoteHelper.Instance == null)
        {
            var mockMissed = new Mock<MockPlayerVoteAreaget_MissedVoteHelper>();
            mockMissed.Setup(h => h.Invoke()).Returns((byte)252);
            MockPlayerVoteAreaget_MissedVoteHelper.Instance = mockMissed.Object;
        }

        if (MockPlayerVoteAreaget_HasNotVotedHelper.Instance == null)
        {
            var mockHasNotVoted = new Mock<MockPlayerVoteAreaget_HasNotVotedHelper>();
            mockHasNotVoted.Setup(h => h.Invoke()).Returns((byte)255);
            MockPlayerVoteAreaget_HasNotVotedHelper.Instance = mockHasNotVoted.Object;
        }

        if (MockPlayerVoteAreaget_SkippedVoteHelper.Instance == null)
        {
            var mockSkipped = new Mock<MockPlayerVoteAreaget_SkippedVoteHelper>();
            mockSkipped.Setup(h => h.Invoke()).Returns((byte)251);
            MockPlayerVoteAreaget_SkippedVoteHelper.Instance = mockSkipped.Object;
        }

        if (MockPlayerVoteAreaget_DeadVoteHelper.Instance == null)
        {
            var mockDead = new Mock<MockPlayerVoteAreaget_DeadVoteHelper>();
            mockDead.Setup(h => h.Invoke()).Returns((byte)254);
            MockPlayerVoteAreaget_DeadVoteHelper.Instance = mockDead.Object;
        }
    }

    public static void SetupTimeHelpers()
    {
        var mockDeltaTime = new Mock<MockTimeget_deltaTimeHelper>();
        mockDeltaTime.Setup(h => h.Invoke()).Returns(0.1f);
        MockTimeget_deltaTimeHelper.Instance = mockDeltaTime.Object;

        var mockFixedDeltaTime = new Mock<MockTimeget_fixedDeltaTimeHelper>();
        mockFixedDeltaTime.Setup(h => h.Invoke()).Returns(0.02f);
        MockTimeget_fixedDeltaTimeHelper.Instance = mockFixedDeltaTime.Object;
    }

    public static Mock<PlayerControl> SetupPlayerControlMocks()
    {
        if (MockPlayerControlget_LocalPlayerHelper.Instance != null)
        {
            try
            {
                var localPlayer = PlayerControl.LocalPlayer;
                if (localPlayer != null)
                {
                    return Mock<PlayerControl>.Get(localPlayer);
                }
            }
            catch (Exception)
            {
            }
        }

        var mockPlayer = new Mock<PlayerControl>(IntPtr.Zero);
        var mockLocalHelper = new Mock<MockPlayerControlget_LocalPlayerHelper>();
        mockLocalHelper.Setup(h => h.Invoke()).Returns(mockPlayer.Object);
        MockPlayerControlget_LocalPlayerHelper.Instance = mockLocalHelper.Object;
        return mockPlayer;
    }

    public static void SetupExtremeSystemTypeManagerMock()
    {
        var instanceField = typeof(ExtremeSystemTypeManager).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static);
        if (instanceField != null)
        {
            var systemManager = (ExtremeSystemTypeManager)RuntimeHelpers.GetUninitializedObject(typeof(ExtremeSystemTypeManager));
            var allSystemsField = typeof(ExtremeSystemTypeManager).GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance);
            if (allSystemsField != null && allSystemsField.GetValue(systemManager) == null)
            {
                allSystemsField.SetValue(systemManager, new System.Collections.Generic.Dictionary<ExtremeSystemType, ExtremeRoles.Module.Interface.IExtremeSystemType>());
            }
            var dirtableSystemsField = typeof(ExtremeSystemTypeManager).GetField("dirtableSystems", BindingFlags.NonPublic | BindingFlags.Instance);
            if (dirtableSystemsField != null && dirtableSystemsField.GetValue(systemManager) == null)
            {
                dirtableSystemsField.SetValue(systemManager, new System.Collections.Generic.Dictionary<ExtremeSystemType, ExtremeRoles.Module.Interface.IDirtableSystemType>());
            }
            var sabotageSystemField = typeof(ExtremeSystemTypeManager).GetField("sabotageSystem", BindingFlags.NonPublic | BindingFlags.Instance);
            if (sabotageSystemField != null && sabotageSystemField.GetValue(systemManager) == null)
            {
                sabotageSystemField.SetValue(systemManager, new System.Collections.Generic.List<ExtremeRoles.Module.Interface.ISabotageExtremeSystemType>());
            }
            var dirtySystemField = typeof(ExtremeSystemTypeManager).GetField("dirtySystem", BindingFlags.NonPublic | BindingFlags.Instance);
            if (dirtySystemField != null && dirtySystemField.GetValue(systemManager) == null)
            {
                dirtySystemField.SetValue(systemManager, new System.Collections.Generic.List<ExtremeSystemType>());
            }
            instanceField.SetValue(null, systemManager);
        }
    }

    public static Mock<AmongUsClient> SetupAmongUsClientMock()
    {
        if (MockAmongUsClientget_InstanceHelper.Instance != null)
        {
            try
            {
                var client = AmongUsClient.Instance;
                if (client != null)
                {
                    return Mock<AmongUsClient>.Get(client);
                }
            }
            catch (Exception)
            {
            }
        }

        var mockClient = new Mock<AmongUsClient>(IntPtr.Zero);
        var mockClientHelper = new Mock<MockAmongUsClientget_InstanceHelper>();
        mockClientHelper.Setup(h => h.Invoke()).Returns(mockClient.Object);
        MockAmongUsClientget_InstanceHelper.Instance = mockClientHelper.Object;
        return mockClient;
    }

    public static Mock<LobbyBehaviour> SetupLobbyMock()
    {
        if (MockLobbyBehaviourget_InstanceHelper.Instance != null)
        {
            try
            {
                var lobby = LobbyBehaviour.Instance;
                if (lobby != null)
                {
                    return Mock<LobbyBehaviour>.Get(lobby);
                }
            }
            catch (Exception)
            {
            }
        }

        var mockLobby = new Mock<LobbyBehaviour>(IntPtr.Zero);
        var mockLobbyInstance = new Mock<MockLobbyBehaviourget_InstanceHelper>();
        mockLobbyInstance.Setup(x => x.Invoke()).Returns(mockLobby.Object);
        MockLobbyBehaviourget_InstanceHelper.Instance = mockLobbyInstance.Object;
        return mockLobby;
    }

    public static Mock<GameData> SetupGameDataMock()
    {
        var mockGameData = new Mock<GameData>(IntPtr.Zero);
        var mockList = new Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo>>(IntPtr.Zero);
        mockGameData.SetupGet(g => g.AllPlayers).Returns(mockList.Object);

        var mockGameDataHelper = new Mock<MockGameDataget_InstanceHelper>();
        mockGameDataHelper.Setup(h => h.Invoke()).Returns(mockGameData.Object);
        MockGameDataget_InstanceHelper.Instance = mockGameDataHelper.Object;

        return mockGameData;
    }

    public static void SetupDebugMode()
    {
        var debugModeProperty = typeof(ExtremeRolesPlugin).GetProperty("DebugMode", BindingFlags.Public | BindingFlags.Static);
        if (debugModeProperty != null && debugModeProperty.GetValue(null) == null)
        {
            string tempPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            var config = new ConfigFile(tempPath, true);
            var entry = config.Bind("DeBug", "DebugMode", false);
            debugModeProperty.SetValue(null, entry);
        }
    }

    public static void SetupVector2Helpers()
    {
        if (UnityEngine.MockVector2CtorHelper.Instance == null)
        {
            var mockCtor = new Mock<UnityEngine.MockVector2CtorHelper>();
            mockCtor.Setup(c => c.Invoke(ref It.Ref<Vector2>.IsAny, It.IsAny<float>(), It.IsAny<float>()))
                .Callback((ref Vector2 v, float x, float y) =>
                {
                    v.x = x;
                    v.y = y;
                });
            UnityEngine.MockVector2CtorHelper.Instance = mockCtor.Object;
        }

        var mockRight = new Mock<MockVector2get_rightHelper>();
        mockRight.Setup(x => x.Invoke()).Returns(new Vector2(1f, 0f));
        MockVector2get_rightHelper.Instance = mockRight.Object;
        var mockRightVec = new Mock<MockVector2get_rightVectorHelper>();
        mockRightVec.Setup(x => x.Invoke()).Returns(new Vector2(1f, 0f));
        MockVector2get_rightVectorHelper.Instance = mockRightVec.Object;

        var mockUp = new Mock<MockVector2get_upHelper>();
        mockUp.Setup(x => x.Invoke()).Returns(new Vector2(0f, 1f));
        MockVector2get_upHelper.Instance = mockUp.Object;
        var mockUpVec = new Mock<MockVector2get_upVectorHelper>();
        mockUpVec.Setup(x => x.Invoke()).Returns(new Vector2(0f, 1f));
        MockVector2get_upVectorHelper.Instance = mockUpVec.Object;

        var mockZero = new Mock<MockVector2get_zeroHelper>();
        mockZero.Setup(x => x.Invoke()).Returns(new Vector2(0f, 0f));
        MockVector2get_zeroHelper.Instance = mockZero.Object;
        var mockZeroVec = new Mock<MockVector2get_zeroVectorHelper>();
        mockZeroVec.Setup(x => x.Invoke()).Returns(new Vector2(0f, 0f));
        MockVector2get_zeroVectorHelper.Instance = mockZeroVec.Object;

        var mockDown = new Mock<MockVector2get_downHelper>();
        mockDown.Setup(x => x.Invoke()).Returns(new Vector2(0f, -1f));
        MockVector2get_downHelper.Instance = mockDown.Object;
        var mockDownVec = new Mock<MockVector2get_downVectorHelper>();
        mockDownVec.Setup(x => x.Invoke()).Returns(new Vector2(0f, -1f));
        MockVector2get_downVectorHelper.Instance = mockDownVec.Object;

        var mockOne = new Mock<MockVector2get_oneHelper>();
        mockOne.Setup(x => x.Invoke()).Returns(new Vector2(1f, 1f));
        MockVector2get_oneHelper.Instance = mockOne.Object;
        var mockOneVec = new Mock<MockVector2get_oneVectorHelper>();
        mockOneVec.Setup(x => x.Invoke()).Returns(new Vector2(1f, 1f));
        MockVector2get_oneVectorHelper.Instance = mockOneVec.Object;

        var mockMultiply = new Mock<MockVector2op_MultiplyHelper>();
        mockMultiply.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>()))
            .Returns((Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y));
        MockVector2op_MultiplyHelper.Instance = mockMultiply.Object;

        var mockMultiply2 = new Mock<MockVector2op_MultiplyHelper2>();
        mockMultiply2.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>()))
            .Returns((Vector2 v, float f) => new Vector2(v.x * f, v.y * f));
        MockVector2op_MultiplyHelper2.Instance = mockMultiply2.Object;

        var mockMultiply3 = new Mock<MockVector2op_MultiplyHelper3>();
        mockMultiply3.Setup(x => x.Invoke(It.IsAny<float>(), It.IsAny<Vector2>()))
            .Returns((float f, Vector2 v) => new Vector2(v.x * f, v.y * f));
        MockVector2op_MultiplyHelper3.Instance = mockMultiply3.Object;

        var mockAdd = new Mock<MockVector2op_AdditionHelper>();
        mockAdd.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>()))
            .Returns((Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y));
        MockVector2op_AdditionHelper.Instance = mockAdd.Object;

        var mockVec2Implicit = new Mock<MockVector2op_ImplicitHelper>();
        mockVec2Implicit.Setup(x => x.Invoke(It.IsAny<Vector3>()))
            .Returns((Vector3 v) => new Vector2(v.x, v.y));
        MockVector2op_ImplicitHelper.Instance = mockVec2Implicit.Object;

        var mockVec2Implicit2 = new Mock<MockVector2op_ImplicitHelper2>();
        mockVec2Implicit2.Setup(x => x.Invoke(It.IsAny<Vector2>()))
            .Returns((Vector2 v) => new Vector3(v.x, v.y, 0f));
        MockVector2op_ImplicitHelper2.Instance = mockVec2Implicit2.Object;

        if (MockVector2op_SubtractionHelper.Instance == null)
        {
            var mockSub = new Mock<MockVector2op_SubtractionHelper>();
            mockSub.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>()))
                .Returns((Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y));
            MockVector2op_SubtractionHelper.Instance = mockSub.Object;
        }

        var mockSqrMag = new Mock<MockVector2SqrMagnitudeHelper>();
        mockSqrMag.Setup(x => x.Invoke(It.IsAny<Vector2>()))
            .Returns((Vector2 v) => v.x * v.x + v.y * v.y);
        MockVector2SqrMagnitudeHelper.Instance = mockSqrMag.Object;

        if (MockVector2get_sqrMagnitudeHelper.Instance == null)
        {
            var mockGetSqrMag = new Mock<MockVector2get_sqrMagnitudeHelper>();
            mockGetSqrMag.Setup(x => x.Invoke(ref It.Ref<Vector2>.IsAny))
                .Returns((ref Vector2 v) => v.x * v.x + v.y * v.y);
            MockVector2get_sqrMagnitudeHelper.Instance = mockGetSqrMag.Object;
        }

        if (MockVector2get_magnitudeHelper.Instance == null)
        {
            var mockMag = new Mock<MockVector2get_magnitudeHelper>();
            mockMag.Setup(x => x.Invoke(ref It.Ref<Vector2>.IsAny))
                .Returns((ref Vector2 v) => MathF.Sqrt(v.x * v.x + v.y * v.y));
            MockVector2get_magnitudeHelper.Instance = mockMag.Object;
        }

        if (UnityEngine.MockVector2DistanceHelper.Instance == null)
        {
            var mockDist = new Mock<UnityEngine.MockVector2DistanceHelper>();
            mockDist.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>()))
                .Returns((Vector2 a, Vector2 b) =>
                {
                    float dx = a.x - b.x;
                    float dy = a.y - b.y;
                    return MathF.Sqrt(dx * dx + dy * dy);
                });
            UnityEngine.MockVector2DistanceHelper.Instance = mockDist.Object;
        }

        var mockRotate = new Mock<MockExtensionsRotateHelper>();
        mockRotate.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>()))
            .Returns((Vector2 v, float degrees) =>
            {
                float rad = degrees * ((float)Math.PI / 180f);
                float cos = (float)Math.Cos(rad);
                float sin = (float)Math.Sin(rad);
                return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
            });
        MockExtensionsRotateHelper.Instance = mockRotate.Object;
    }

    public static void SetupConstantsHelpers()
    {
        var mockBroadcastHelper = new Mock<MockConstantsGetBroadcastVersionHelper>();
        mockBroadcastHelper.Setup(h => h.Invoke()).Returns(50000);
        MockConstantsGetBroadcastVersionHelper.Instance = mockBroadcastHelper.Object;
    }

    public static void SetupCompatModManager()
    {
        InitializeBepInExPaths();
        SetupMockExtremeRolePlugin();
        SetupApplicationHelpers();
        if (CompatModManager.Instance == null)
        {
            CompatModManager.Initialize();
        }
    }

    private static void InitializeBepInExPaths()
    {
        try
        {
            string tempCfg = Path.Combine(Path.GetTempPath(), "bepinex.cfg");
            var setBepInExConfigPath = typeof(BepInEx.Paths).GetMethod("set_BepInExConfigPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            setBepInExConfigPath?.Invoke(null, new object[] { tempCfg });

            var setConfigPath = typeof(BepInEx.Paths).GetMethod("set_ConfigPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            setConfigPath?.Invoke(null, new object[] { tempCfg });

            var setBepInRootPath = typeof(BepInEx.Paths).GetMethod("set_BepInExRootPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            setBepInRootPath?.Invoke(null, new object[] { Path.GetTempPath() });
        }
        catch { }
    }

	public static ExtremeRolesPlugin SetupMockExtremeRolePlugin()
	{
		var plugin = ExtremeRolesPlugin.Instance;
		if (plugin == null)
		{
			plugin = (ExtremeRolesPlugin)RuntimeHelpers.GetUninitializedObject(typeof(ExtremeRolesPlugin));
			var instanceField = typeof(ExtremeRolesPlugin).GetField("<Instance>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
			instanceField?.SetValue(null, plugin);
		}

		var providerField = typeof(ExtremeRolesPlugin).GetField("<Provider>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
		if (providerField != null)
		{
			var provider = ExtremeRolesPlugin.BuildProvider();
			providerField.SetValue(plugin, provider);
		}

		SetupLogger();
		SetupDebugMode();
		return ExtremeRolesPlugin.Instance!;
	}

	public static void SetupApplicationHelpers()
	{
		if (MockApplicationget_dataPathHelper.Instance == null)
		{
			var mockDataPath = new Mock<MockApplicationget_dataPathHelper>();
			mockDataPath.Setup(h => h.Invoke()).Returns(Path.Combine(Path.GetTempPath(), "AmongUs_Data"));
			MockApplicationget_dataPathHelper.Instance = mockDataPath.Object;
		}

		if (MockApplicationget_versionHelper.Instance == null)
		{
			var mockVersion = new Mock<MockApplicationget_versionHelper>();
			mockVersion.Setup(h => h.Invoke()).Returns("2024.3.5");
			MockApplicationget_versionHelper.Instance = mockVersion.Object;
		}
	}

	public static void SetupLogger(string loggerName = "UnitTest")
	{
		var loggerField = typeof(ExtremeRolesPlugin).GetField("Logger", BindingFlags.NonPublic | BindingFlags.Static);
		if (loggerField != null && loggerField.GetValue(null) == null)
		{
			loggerField.SetValue(null, BepInEx.Logging.Logger.CreateLogSource("UnitTest"));
		}
	}

	public static void SetupMockConfig(ExtremeRolesPlugin plugin)
	{
		var config = new ConfigFile(Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid():N}.cfg"), true);
		var configField = typeof(BasePlugin).GetField("<Config>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
		configField?.SetValue(plugin, config);
	}

	public static void SetupMockHttps(ExtremeRolesPlugin plugin, HttpClient? client = null)
	{
		typeof(ExtremeRolesPlugin).GetField("<Http>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(plugin, client ?? new HttpClient());
	}

	public static Mock<T> SetupDestroyableSingletonMock<T>() where T : DestroyableSingleton<T>
	{
		var mock = new Mock<T>(IntPtr.Zero);
		var mockSingleton = new Mock<MockDestroyableSingletonget_InstanceHelper<T>>();
		MockDestroyableSingletonget_InstanceHelper<T>.Instance = mockSingleton.Object;
		mockSingleton.Setup(x => x.Invoke()).Returns(mock.Object);

		var mockExists = new Mock<MockDestroyableSingletonget_InstanceExistsHelper<T>>();
		MockDestroyableSingletonget_InstanceExistsHelper<T>.Instance = mockExists.Object;
		mockExists.Setup(x => x.Invoke()).Returns(true);

		return mock;
	}

	public static void SetupMathfHelpers()
    {
        var mockClamp01 = new Mock<MockMathfClamp01Helper>();
        mockClamp01.Setup(h => h.Invoke(It.IsAny<float>())).Returns((float f) => Math.Clamp(f, 0f, 1f));
        MockMathfClamp01Helper.Instance = mockClamp01.Object;

        var mockClamp = new Mock<MockMathfClampHelper>();
        mockClamp.Setup(h => h.Invoke(It.IsAny<float>(), It.IsAny<float>(), It.IsAny<float>())).Returns((float v, float min, float max) => Math.Clamp(v, min, max));
        MockMathfClampHelper.Instance = mockClamp.Object;

        var mockClamp2 = new Mock<MockMathfClampHelper2>();
        mockClamp2.Setup(h => h.Invoke(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>())).Returns((int v, int min, int max) => Math.Clamp(v, min, max));
        MockMathfClampHelper2.Instance = mockClamp2.Object;

        var mockMax = new Mock<MockMathfMaxHelper>();
        mockMax.Setup(h => h.Invoke(It.IsAny<float>(), It.IsAny<float>())).Returns((float a, float b) => Math.Max(a, b));
        MockMathfMaxHelper.Instance = mockMax.Object;

        var mockMin = new Mock<MockMathfMinHelper>();
        mockMin.Setup(h => h.Invoke(It.IsAny<float>(), It.IsAny<float>())).Returns((float a, float b) => Math.Min(a, b));
        MockMathfMinHelper.Instance = mockMin.Object;

        var mockAbs = new Mock<MockMathfAbsHelper>();
        mockAbs.Setup(h => h.Invoke(It.IsAny<float>())).Returns((float f) => Math.Abs(f));
        MockMathfAbsHelper.Instance = mockAbs.Object;

        var mockCeilToInt = new Mock<MockMathfCeilToIntHelper>();
        mockCeilToInt.Setup(h => h.Invoke(It.IsAny<float>())).Returns((float f) => (int)Math.Ceiling(f));
        MockMathfCeilToIntHelper.Instance = mockCeilToInt.Object;

        if (UnityEngine.MockMathfRoundHelper.Instance == null)
        {
            var mockRound = new Mock<UnityEngine.MockMathfRoundHelper>();
            mockRound.Setup(h => h.Invoke(It.IsAny<float>())).Returns((float f) => (float)Math.Round(f));
            UnityEngine.MockMathfRoundHelper.Instance = mockRound.Object;
        }

        if (UnityEngine.MockMathfLerpHelper.Instance == null)
        {
            var mockLerp = new Mock<UnityEngine.MockMathfLerpHelper>();
            mockLerp.Setup(h => h.Invoke(It.IsAny<float>(), It.IsAny<float>(), It.IsAny<float>()))
                .Returns((float a, float b, float t) =>
                {
                    float clampedT = Math.Clamp(t, 0f, 1f);
                    return a + (b - a) * clampedT;
                });
            UnityEngine.MockMathfLerpHelper.Instance = mockLerp.Object;
        }
    }

    public static void SetupColorHelpers()
    {
        if (UnityEngine.MockColor32CtorHelper.Instance == null)
        {
            var mockCtor = new Mock<UnityEngine.MockColor32CtorHelper>();
            UnityEngine.MockColor32CtorHelper.Instance = mockCtor.Object;
        }

        if (UnityEngine.MockColorCtorHelper.Instance == null)
        {
            var mockCtor = new Mock<UnityEngine.MockColorCtorHelper>();
            UnityEngine.MockColorCtorHelper.Instance = mockCtor.Object;
        }

        if (UnityEngine.MockColorCtorHelper2.Instance == null)
        {
            var mockCtor2 = new Mock<UnityEngine.MockColorCtorHelper2>();
            UnityEngine.MockColorCtorHelper2.Instance = mockCtor2.Object;
        }
        var mockToHtml = new Mock<MockColorUtilityToHtmlStringRGBAHelper>();
        mockToHtml.Setup(x => x.Invoke(It.IsAny<Color>())).Returns("FFFFFF");
        MockColorUtilityToHtmlStringRGBAHelper.Instance = mockToHtml.Object;

        var mockColorEq = new Mock<MockColorop_EqualityHelper>();
        mockColorEq.Setup(x => x.Invoke(It.IsAny<Color>(), It.IsAny<Color>()))
            .Returns((Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a);
        MockColorop_EqualityHelper.Instance = mockColorEq.Object;

        var mockColorIneq = new Mock<MockColorop_InequalityHelper>();
        mockColorIneq.Setup(x => x.Invoke(It.IsAny<Color>(), It.IsAny<Color>()))
            .Returns((Color a, Color b) => a.r != b.r || a.g != b.g || a.b != b.b || a.a != b.a);
        MockColorop_InequalityHelper.Instance = mockColorIneq.Object;

        var mockRandomInitState = new Mock<MockRandomInitStateHelper>();
        MockRandomInitStateHelper.Instance = mockRandomInitState.Object;

        MockColor32op_ImplicitHelper.Instance = new Mock<MockColor32op_ImplicitHelper>().Object;
        MockColor32op_ImplicitHelper2.Instance = new Mock<MockColor32op_ImplicitHelper2>().Object;
        MockColorop_ImplicitHelper.Instance = new Mock<MockColorop_ImplicitHelper>().Object;
        MockColorop_ImplicitHelper2.Instance = new Mock<MockColorop_ImplicitHelper2>().Object;

        MockColorget_blackHelper.Instance = new Mock<MockColorget_blackHelper>().Object;
        MockColorget_blueHelper.Instance = new Mock<MockColorget_blueHelper>().Object;
        MockColorget_clearHelper.Instance = new Mock<MockColorget_clearHelper>().Object;
        MockColorget_cyanHelper.Instance = new Mock<MockColorget_cyanHelper>().Object;
        MockColorget_grayHelper.Instance = new Mock<MockColorget_grayHelper>().Object;
        MockColorget_greenHelper.Instance = new Mock<MockColorget_greenHelper>().Object;
        MockColorget_greyHelper.Instance = new Mock<MockColorget_greyHelper>().Object;
        MockColorget_magentaHelper.Instance = new Mock<MockColorget_magentaHelper>().Object;
        MockColorget_redHelper.Instance = new Mock<MockColorget_redHelper>().Object;
        MockColorget_whiteHelper.Instance = new Mock<MockColorget_whiteHelper>().Object;
        MockColorget_yellowHelper.Instance = new Mock<MockColorget_yellowHelper>().Object;
    }

    public static void SetupPaletteHelpers()
    {
        var mockCrewmateBlue = new Mock<MockPaletteget_CrewmateBlueHelper>();
        mockCrewmateBlue.Setup(x => x.Invoke()).Returns(new Color32(115, 165, 255, 255));
        MockPaletteget_CrewmateBlueHelper.Instance = mockCrewmateBlue.Object;

        var mockImpostorRed = new Mock<MockPaletteget_ImpostorRedHelper>();
        mockImpostorRed.Setup(x => x.Invoke()).Returns(new Color32(255, 25, 25, 255));
        MockPaletteget_ImpostorRedHelper.Instance = mockImpostorRed.Object;

        var mockWhite = new Mock<MockPaletteget_WhiteHelper>();
        mockWhite.Setup(x => x.Invoke()).Returns(new Color32(255, 255, 255, 255));
        MockPaletteget_WhiteHelper.Instance = mockWhite.Object;

        var mockClearWhite = new Mock<MockPaletteget_ClearWhiteHelper>();
        mockClearWhite.Setup(x => x.Invoke()).Returns(new Color32(255, 255, 255, 0));
        MockPaletteget_ClearWhiteHelper.Instance = mockClearWhite.Object;

        var mockBlack = new Mock<MockPaletteget_BlackHelper>();
        mockBlack.Setup(x => x.Invoke()).Returns(new Color32(0, 0, 0, 255));
        MockPaletteget_BlackHelper.Instance = mockBlack.Object;

        var mockEnabledColor = new Mock<MockPaletteget_EnabledColorHelper>();
        mockEnabledColor.Setup(x => x.Invoke()).Returns(new Color32(255, 255, 255, 255));
        MockPaletteget_EnabledColorHelper.Instance = mockEnabledColor.Object;

        var mockDisabledClear = new Mock<MockPaletteget_DisabledClearHelper>();
        mockDisabledClear.Setup(x => x.Invoke()).Returns(new Color32(0, 0, 0, 0));
        MockPaletteget_DisabledClearHelper.Instance = mockDisabledClear.Object;

        var mockDisabledGrey = new Mock<MockPaletteget_DisabledGreyHelper>();
        mockDisabledGrey.Setup(x => x.Invoke()).Returns(new Color32(128, 128, 128, 255));
        MockPaletteget_DisabledGreyHelper.Instance = mockDisabledGrey.Object;
    }

    public static void SetupUnityObjectOperators()
    {
        var mockEq = new Mock<MockObjectop_EqualityHelper>();
        mockEq.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<UnityEngine.Object>()))
            .Returns((UnityEngine.Object x, UnityEngine.Object y) =>
            {
                if (ReferenceEquals(x, y))
                {
                    return true;
                }
                if (ReferenceEquals(x, null) || ReferenceEquals(y, null))
                {
                    return false;
                }
                return ReferenceEquals(x, y);
            });
        MockObjectop_EqualityHelper.Instance = mockEq.Object;

        var mockIneq = new Mock<MockObjectop_InequalityHelper>();
        mockIneq.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<UnityEngine.Object>()))
            .Returns((UnityEngine.Object x, UnityEngine.Object y) =>
            {
                if (ReferenceEquals(x, y))
                {
                    return false;
                }
                if (ReferenceEquals(x, null) || ReferenceEquals(y, null))
                {
                    return true;
                }
                return !ReferenceEquals(x, y);
            });
        MockObjectop_InequalityHelper.Instance = mockIneq.Object;

        var mockImplicit = new Mock<MockObjectop_ImplicitHelper>();
        mockImplicit.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>()))
            .Returns((UnityEngine.Object obj) => !ReferenceEquals(obj, null));
        MockObjectop_ImplicitHelper.Instance = mockImplicit.Object;

        var mockUnityActionImplicit = new Mock<MockUnityActionop_ImplicitHelper>();
        mockUnityActionImplicit.Setup(x => x.Invoke(It.IsAny<Action>()))
            .Returns((Action act) => act != null ? new UnityEngine.Events.UnityAction(IntPtr.Zero) : null!);
        MockUnityActionop_ImplicitHelper.Instance = mockUnityActionImplicit.Object;

        var mockDestroy = new Mock<MockObjectDestroyHelper>();
        mockDestroy.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<float>()));
        MockObjectDestroyHelper.Instance = mockDestroy.Object;

        var mockDestroy2 = new Mock<MockObjectDestroyHelper2>();
        mockDestroy2.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>()));
        MockObjectDestroyHelper2.Instance = mockDestroy2.Object;

        var mockMiscDestroy = new Mock<MockMiscDestroyHelper>();
        mockMiscDestroy.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>()));
        MockMiscDestroyHelper.Instance = mockMiscDestroy.Object;

        var mockFindObjects = new Mock<MockObjectFindObjectsOfTypeHelper>();
        mockFindObjects.Setup(x => x.Invoke(It.IsAny<Il2CppSystem.Type>())).Returns(new Il2CppReferenceArray<UnityEngine.Object>(IntPtr.Zero));
        MockObjectFindObjectsOfTypeHelper.Instance = mockFindObjects.Object;

        var mockFindObjects2 = new Mock<MockObjectFindObjectsOfTypeHelper2>();
        mockFindObjects2.Setup(x => x.Invoke(It.IsAny<Il2CppSystem.Type>(), It.IsAny<bool>())).Returns((Il2CppReferenceArray<UnityEngine.Object>)null!);
        MockObjectFindObjectsOfTypeHelper2.Instance = mockFindObjects2.Object;

        MockObjectFindObjectsOfTypeHelper3.Instance = new Mock<MockObjectFindObjectsOfTypeHelper3>().Object;
        MockObjectFindObjectsOfTypeHelper4.Instance = new Mock<MockObjectFindObjectsOfTypeHelper4>().Object;
    }
}
