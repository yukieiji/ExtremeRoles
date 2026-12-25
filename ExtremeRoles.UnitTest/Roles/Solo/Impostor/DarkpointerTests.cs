using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using ExtremeRoles.GameMode;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor.Darkpointer;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using Moq;
using UnityEngine;
using Xunit;

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class DarkpointerTests
{
	private sealed class MockUnityObjectFactory : IUnityObjectFactory
	{
		public readonly List<GameObject> CreatedGameObjects = new();

		public GameObject CreateGameObject(string name)
		{
			var mockGo = new Mock<GameObject>(IntPtr.Zero);
			var mockTrans = new Mock<Transform>(IntPtr.Zero);
			var mockSr = new Mock<SpriteRenderer>(IntPtr.Zero);

			mockGo.SetupGet(g => g.transform).Returns(mockTrans.Object);
			mockGo.Setup(g => g.AddComponent<SpriteRenderer>()).Returns(mockSr.Object);
			mockGo.Setup(g => g.AddComponent(It.IsAny<Il2CppSystem.Type>())).Returns(mockSr.Object);

			this.CreatedGameObjects.Add(mockGo.Object);
			return mockGo.Object;
		}

		public Sprite LoadRoleSprite(ExtremeRoleId roleId) => new Mock<Sprite>(IntPtr.Zero).Object;
		public Sprite LoadRoleSprite(ExtremeRoleId roleId, string img) => new Mock<Sprite>(IntPtr.Zero).Object;
		public Material CreateSpriteMaterial() => new Mock<Material>(IntPtr.Zero).Object;
		public Vector3 CreateMapPos(Vector2 target, float offset = 1000.0f) => new Vector3(target.x, target.y, target.y / offset);
		public Mesh CreateMesh() => new Mock<Mesh>(IntPtr.Zero).Object;
	}

	private readonly Mock<AmongUsClient> mockClient;
	private readonly Mock<PlayerControl> mockLocalPlayer;
	private readonly Mock<NetworkedPlayerInfo> mockLocalData;
	private readonly Mock<UseButton> mockUseButton;
	private readonly MockUnityObjectFactory mockFactory;

	public DarkpointerTests()
	{
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupUnityObjectOperators();
		MockSetupHelper.SetupVector3Helpers();
		MockSetupHelper.SetupPaletteHelpers();

		var cachedPtrField = typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.NonPublic | BindingFlags.Instance);

		MockPlayerControlget_LocalPlayerHelper.Instance = null!;
		this.mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		cachedPtrField?.SetValue(this.mockLocalPlayer.Object, (IntPtr)1);
		this.mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)0);
		this.mockLocalPlayer.SetupGet(p => p.NetId).Returns((uint)1);
		this.mockLocalPlayer.SetupGet(p => p.CanMove).Returns(true);

		var mockPlayerTransform = new Mock<Transform>(IntPtr.Zero);
		this.mockLocalPlayer.SetupGet(p => p.transform).Returns(mockPlayerTransform.Object);
		this.mockLocalPlayer.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));

		this.mockLocalData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		cachedPtrField?.SetValue(this.mockLocalData.Object, (IntPtr)1);
		this.mockLocalData.SetupGet(d => d.PlayerId).Returns((byte)0);
		this.mockLocalData.SetupGet(d => d.IsDead).Returns(false);
		this.mockLocalData.SetupGet(d => d.Disconnected).Returns(false);
		this.mockLocalData.SetupGet(d => d.Object).Returns(this.mockLocalPlayer.Object);
		this.mockLocalPlayer.SetupGet(p => p.Data).Returns(this.mockLocalData.Object);

		PlayerCache.RemovePlayerControl(_ => true);
		PlayerCache.AddPlayerControl(this.mockLocalPlayer.Object);

		this.mockFactory = new MockUnityObjectFactory();

		var system = new DarkpointerDarknessSystem(2.5f, this.mockFactory);
		ExtremeSystemTypeManager.Instance.TryAdd(ExtremeSystemType.DarkpointerDarkness, system);

		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);

		if (ExtremeGameModeManager.Instance == null)
		{
			ExtremeGameModeManager.Create(GameModes.Normal);
		}

		MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
		MockSetupHelper.SetupGameOptionsManagerMock();
		MockSetupHelper.SetupOptionManager();

		PlayerCache.RemovePlayerControl(_ => true);
		PlayerCache.AddPlayerControl(this.mockLocalPlayer.Object);

		SetupAssetBundleMock();

		this.mockClient = MockSetupHelper.SetupAmongUsClientMock();
		this.mockClient.SetupGet(c => c.AmHost).Returns(true);

		var writtenBytes = new List<byte>();
		var mockWriter = new Mock<MessageWriter>(IntPtr.Zero);
		mockWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => writtenBytes.Add(b));
		mockWriter.Setup(w => w.ToByteArray(It.IsAny<bool>())).Returns(new Mock<Il2CppStructArray<byte>>(IntPtr.Zero).Object);

		this.mockClient.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(mockWriter.Object);

		var mockGet = new Mock<Hazel.MockMessageWriterGetHelper>();
		mockGet.Setup(g => g.Invoke(It.IsAny<SendOption>())).Returns(mockWriter.Object);
		Hazel.MockMessageWriterGetHelper.Instance = mockGet.Object;

		var mockReaderHelper = new Mock<Hazel.MockMessageReaderGetHelper>();
		mockReaderHelper.Setup(g => g.Invoke(It.IsAny<Il2CppStructArray<byte>>()))
			.Returns(() =>
			{
				var mockReader = new Mock<MessageReader>();
				if (writtenBytes.Count > 0)
				{
					var bytesCopy = new List<byte>(writtenBytes);
					writtenBytes.Clear();
					var seqByte = mockReader.SetupSequence(r => r.ReadByte());
					foreach (var b in bytesCopy)
					{
						seqByte.Returns(b);
					}
					var seqSingle = mockReader.SetupSequence(r => r.ReadSingle());
					seqSingle.Returns(0f).Returns(0f);
				}
				return mockReader.Object;
			});
		Hazel.MockMessageReaderGetHelper.Instance = mockReaderHelper.Object;

		var mockWriteNetObj = new Mock<InnerNet.MockMessageExtensionsWriteNetObjectHelper>();
		mockWriteNetObj.Setup(w => w.Invoke(It.IsAny<MessageWriter>(), It.IsAny<InnerNetObject>()));
		InnerNet.MockMessageExtensionsWriteNetObjectHelper.Instance = mockWriteNetObj.Object;

		var mockMeetingHudHelper = new Mock<MockMeetingHudget_InstanceHelper>();
		mockMeetingHudHelper.Setup(x => x.Invoke()).Returns((MeetingHud)null!);
		MockMeetingHudget_InstanceHelper.Instance = mockMeetingHudHelper.Object;

		var mockExileControllerHelper = new Mock<MockExileControllerget_InstanceHelper>();
		mockExileControllerHelper.Setup(x => x.Invoke()).Returns((ExileController)null!);
		MockExileControllerget_InstanceHelper.Instance = mockExileControllerHelper.Object;

		var mockIntroHelper = new Mock<MockIntroCutsceneget_InstanceHelper>();
		mockIntroHelper.Setup(x => x.Invoke()).Returns((IntroCutscene)null!);
		MockIntroCutsceneget_InstanceHelper.Instance = mockIntroHelper.Object;

		var mockHud = MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();
		this.mockUseButton = new Mock<UseButton>(IntPtr.Zero);
		this.mockUseButton.SetupGet(b => b.isActiveAndEnabled).Returns(false);
		mockHud.SetupGet(h => h.UseButton).Returns(this.mockUseButton.Object);

		if (ExtremeRolesPlugin.ShipState == null)
		{
			var shipStateProp = typeof(ExtremeRolesPlugin).GetProperty(
				nameof(ExtremeRolesPlugin.ShipState),
				BindingFlags.Public | BindingFlags.Static);
			shipStateProp?.SetValue(null, new ExtremeRoles.Module.ExtremeShipStatus.ExtremeShipStatus());
		}
	}

	private static void SetupAssetBundleMock()
	{
		var mockSprite = new Mock<Sprite>(IntPtr.Zero);

		var mockAssetBundle = new Mock<AssetBundle>(IntPtr.Zero);
		mockAssetBundle.Setup(b => b.LoadAsset(It.IsAny<string>(), It.IsAny<Il2CppSystem.Type>()))
			.Returns(mockSprite.Object);

		var field = typeof(UnityObjectLoader).GetField("cachedBundle", BindingFlags.NonPublic | BindingFlags.Static);
		if (field?.GetValue(null) is Dictionary<string, AssetBundle> dict)
		{
			dict[ObjectPath.GetRoleAssetPath(ExtremeRoleId.Darkpointer)] = mockAssetBundle.Object;
		}
	}

	private static void InitializeRole(SingleRoleBase role, byte playerId = 0)
	{
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[playerId] = role;
	}

	[Fact]
	public void Initialize_RegistersDarkpointerRoleAndImpostorTeam()
	{
		var role = new DarkpointerRole();
		InitializeRole(role);

		Assert.Equal(ExtremeRoleId.Darkpointer, role.Core.Id);
		Assert.True(role.IsImpostor());
	}

	[Fact]
	public void DarkpointerDarknessSystem_PlaceDarknessAndIsPlayerInDarkness()
	{
		PlayerCache.RemovePlayerControl(_ => true);
		PlayerCache.AddPlayerControl(this.mockLocalPlayer.Object);

		var system = ExtremeSystemTypeManager.Instance.CreateOrGet<DarkpointerDarknessSystem>(
			ExtremeSystemType.DarkpointerDarkness, () => new DarkpointerDarknessSystem(2.5f, this.mockFactory));

		system.Reset(ResetTiming.MeetingStart);

		system.PlaceDarkness(0);

		Assert.True(system.IsPlayerInDarkness(this.mockLocalPlayer.Object));

		// Move player outside range
		this.mockLocalPlayer.Setup(p => p.GetTruePosition()).Returns(new Vector2(50f, 50f));
		Assert.False(system.IsPlayerInDarkness(this.mockLocalPlayer.Object));

		// Reset position
		this.mockLocalPlayer.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));
	}

	[Fact]
	public void DarkpointerDarknessSystem_RemoveDarknessRemovesCircleAndUnlocksReport()
	{
		PlayerCache.RemovePlayerControl(_ => true);
		PlayerCache.AddPlayerControl(this.mockLocalPlayer.Object);

		var system = ExtremeSystemTypeManager.Instance.CreateOrGet<DarkpointerDarknessSystem>(
			ExtremeSystemType.DarkpointerDarkness, () => new DarkpointerDarknessSystem(2.5f, this.mockFactory));

		system.Reset(ResetTiming.MeetingStart);

		system.PlaceDarkness(0);

		system.Deteriorate(1f);
		Assert.True(ButtonLockSystem.IsReportButtonLock());

		system.RemoveDarkness(0);
		system.Deteriorate(1f);
		Assert.False(system.IsPlayerInDarkness(this.mockLocalPlayer.Object));
		Assert.False(ButtonLockSystem.IsReportButtonLock());
	}

	[Fact]
	public void DarkpointerDarknessSystem_ResetOnMeetingStartClearsCirclesAndUnlocksReport()
	{
		PlayerCache.RemovePlayerControl(_ => true);
		PlayerCache.AddPlayerControl(this.mockLocalPlayer.Object);

		var system = ExtremeSystemTypeManager.Instance.CreateOrGet<DarkpointerDarknessSystem>(
			ExtremeSystemType.DarkpointerDarkness, () => new DarkpointerDarknessSystem(2.5f, this.mockFactory));

		system.PlaceDarkness(0);
		system.Deteriorate(1f);
		Assert.True(ButtonLockSystem.IsReportButtonLock());

		system.Reset(ResetTiming.MeetingStart);
		Assert.False(system.IsPlayerInDarkness(this.mockLocalPlayer.Object));
		Assert.False(ButtonLockSystem.IsReportButtonLock());
	}

	[Fact]
	public void DarkpointerRole_UseAbilityAndCleanUp_PlacesAndRemovesDarkness()
	{
		PlayerCache.RemovePlayerControl(_ => true);
		PlayerCache.AddPlayerControl(this.mockLocalPlayer.Object);

		var role = new DarkpointerRole();
		InitializeRole(role);

		var system = ExtremeSystemTypeManager.Instance.CreateOrGet<DarkpointerDarknessSystem>(
			ExtremeSystemType.DarkpointerDarkness, () => new DarkpointerDarknessSystem(2.5f, this.mockFactory));

		system.Reset(ResetTiming.MeetingStart);

		bool used = role.UseAbility();
		Assert.True(used);
		Assert.True(system.IsPlayerInDarkness(this.mockLocalPlayer.Object));

		role.CleanUp();
		Assert.False(system.IsPlayerInDarkness(this.mockLocalPlayer.Object));
	}

	[Fact]
	public void DarkpointerDarknessSystem_PlaceDarkness_LocalPlayerPlacesCircle()
	{
		PlayerCache.RemovePlayerControl(_ => true);
		PlayerCache.AddPlayerControl(this.mockLocalPlayer.Object);

		var localFactory = new MockUnityObjectFactory();
		var system = new DarkpointerDarknessSystem(2.5f, localFactory);

		system.PlaceDarkness(0);

		Assert.Single(localFactory.CreatedGameObjects);
		Assert.True(system.IsPlayerInDarkness(this.mockLocalPlayer.Object));
	}

	[Fact]
	public void DarkpointerDarknessSystem_PlaceDarkness_OtherPlayerPlacesCircle()
	{
		var cachedPtrField = typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.NonPublic | BindingFlags.Instance);

		var mockOtherPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		cachedPtrField?.SetValue(mockOtherPlayer.Object, (IntPtr)2);
		mockOtherPlayer.SetupGet(p => p.PlayerId).Returns((byte)2);
		mockOtherPlayer.SetupGet(p => p.NetId).Returns((uint)2);

		var mockOtherTransform = new Mock<Transform>(IntPtr.Zero);
		mockOtherPlayer.SetupGet(p => p.transform).Returns(mockOtherTransform.Object);
		mockOtherPlayer.Setup(p => p.GetTruePosition()).Returns(new Vector2(30f, 30f));

		var mockOtherData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		cachedPtrField?.SetValue(mockOtherData.Object, (IntPtr)2);
		mockOtherData.SetupGet(d => d.PlayerId).Returns((byte)2);
		mockOtherData.SetupGet(d => d.Object).Returns(mockOtherPlayer.Object);
		mockOtherPlayer.SetupGet(p => p.Data).Returns(mockOtherData.Object);

		PlayerCache.AddPlayerControl(mockOtherPlayer.Object);

		var localFactory = new MockUnityObjectFactory();
		var system = new DarkpointerDarknessSystem(2.5f, localFactory);

		system.PlaceDarkness(2);

		Assert.Single(localFactory.CreatedGameObjects);
	}

	[Theory]
	[InlineData(false, true, false, true)]
	[InlineData(false, false, true, true)]
	[InlineData(false, false, false, false)]
	[InlineData(true, true, false, false)]
	[InlineData(true, false, true, false)]
	public void IsAbilityUse_ReturnsExpectedResult(
		bool isDead, bool canMove, bool inVent, bool expected)
	{
		// Arrange
		this.mockLocalData.SetupGet(d => d.IsDead).Returns(isDead);
		this.mockLocalPlayer.SetupGet(p => p.CanMove).Returns(canMove);
		this.mockLocalPlayer.SetupGet(p => p.inVent).Returns(inVent);
		var role = new DarkpointerRole();
		InitializeRole(role);

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(false, true, false, true)]
	[InlineData(false, false, true, true)]
	[InlineData(false, false, false, false)]
	[InlineData(true, false, true, false)]
	[InlineData(true, true, false, false)]
	public void DarkpointerButtonActivator_IsActive_ReturnsExpectedResult(
		bool isDead, bool useButtonActive, bool inVent, bool expected)
	{
		// Arrange
		this.mockLocalData.SetupGet(d => d.IsDead).Returns(isDead);
		this.mockLocalPlayer.SetupGet(p => p.IsKillTimerEnabled).Returns(false);
		this.mockLocalPlayer.SetupGet(p => p.ForceKillTimerContinue).Returns(false);
		this.mockLocalPlayer.SetupGet(p => p.inVent).Returns(inVent);
		this.mockUseButton.SetupGet(b => b.isActiveAndEnabled).Returns(useButtonActive);
		var activator = new DarkpointerRole.DarkpointerButtonActivator();

		// Act
		bool result = activator.IsActive();

		// Assert
		Assert.Equal(expected, result);
	}

	[Fact]
	public void DarkpointerButtonActivator_IsActive_WhenInVentAndMeetingOpen_ReturnsFalse()
	{
		// Arrange
		var cachedPtrField = typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.NonPublic | BindingFlags.Instance);
		var mockMeeting = new Mock<MeetingHud>(IntPtr.Zero);
		cachedPtrField?.SetValue(mockMeeting.Object, (IntPtr)3);
		var mockMeetingHudHelper = new Mock<MockMeetingHudget_InstanceHelper>();
		mockMeetingHudHelper.Setup(x => x.Invoke()).Returns(mockMeeting.Object);
		MockMeetingHudget_InstanceHelper.Instance = mockMeetingHudHelper.Object;

		this.mockLocalData.SetupGet(d => d.IsDead).Returns(false);
		this.mockLocalPlayer.SetupGet(p => p.IsKillTimerEnabled).Returns(false);
		this.mockLocalPlayer.SetupGet(p => p.ForceKillTimerContinue).Returns(false);
		this.mockLocalPlayer.SetupGet(p => p.inVent).Returns(true);
		this.mockUseButton.SetupGet(b => b.isActiveAndEnabled).Returns(false);
		var activator = new DarkpointerRole.DarkpointerButtonActivator();

		// Act
		bool result = activator.IsActive();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void DarkpointerRole_CreateAbility_UseAbility_CleanUp_AndResets_CoverRemainingBranches()
	{
		using var context = new RoleTestContext();
		context.AddCachedRoleSpriteBundle(ExtremeRoleId.Darkpointer);
		var role = new DarkpointerRole();
		InitializeRole(role, 1);
		// Remove local system handler so RPC executes without spawning GameObject inside DarkCircle
		var allSystems = (Dictionary<ExtremeSystemType, ExtremeRoles.Module.Interface.IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.DarkpointerDarkness);

		// Act
		role.CreateAbility();
		bool check = role.IsAbilityCheck();
		context.ResetRpcBuffers();
		bool used = role.UseAbility();
		role.CleanUp();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);
		role.RolePlayerKilledAction(context.LocalPlayerMock.Object, context.LocalPlayerMock.Object);
		role.AllReset(context.LocalPlayerMock.Object);

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(check);
		Assert.True(used);
		Assert.NotEmpty(context.LastSentSystemBytes);
	}
}
