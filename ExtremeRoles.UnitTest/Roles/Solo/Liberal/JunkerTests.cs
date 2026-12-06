using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using UnityEngine.Events;
using Xunit;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Liberal;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Liberal;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class JunkerTests : IDisposable
{
	private delegate bool AnythingBetweenOrig(Vector2 source, Vector2 target, int layerMask, bool useTriggers);
	private delegate bool AnythingBetweenHook(AnythingBetweenOrig orig, Vector2 source, Vector2 target, int layerMask, bool useTriggers);

	private delegate RPCOperator.RpcCaller CreateCallerOrig(uint netId, RPCOperator.Command command);
	private delegate RPCOperator.RpcCaller CreateCallerHook(CreateCallerOrig orig, uint netId, RPCOperator.Command command);

	private delegate void RpcWriteByteOrig(RPCOperator.RpcCaller self, byte value);
	private delegate void RpcWriteByteHook(RpcWriteByteOrig orig, RPCOperator.RpcCaller self, byte value);

	private delegate void RpcDisposeOrig(RPCOperator.RpcCaller self);
	private delegate void RpcDisposeHook(RpcDisposeOrig orig, RPCOperator.RpcCaller self);

	private delegate void CleanDeadBodyOrig(byte playerId);
	private delegate void CleanDeadBodyHook(CleanDeadBodyOrig orig, byte playerId);

	private const byte localPlayerId = 1;
	private const byte deadBodyOwnerId = 10;
	private const byte activeTargetBodyId = 5;

	private readonly Hook anythingBetweenHook;
	private readonly Hook createCallerHook;
	private readonly Hook rpcWriteByteHook;
	private readonly Hook rpcDisposeHook;
	private readonly Hook cleanDeadBodyHook;

	private readonly Mock<AmongUsClient> mockClient;
	private readonly Mock<PlayerControl> mockLocalPlayer;
	private readonly Mock<NetworkedPlayerInfo> mockLocalPlayerData;
	private readonly Mock<MessageWriter> mockWriter;
	private readonly Mock<GameData> mockGameData;

	private readonly List<RPCOperator.Command> rpcCallerCommands = [];
	private readonly List<byte> cleanedDeadBodyIds = [];
	private readonly List<byte> writtenBytes = [];
	private readonly List<float> writtenFloats = [];

	public JunkerTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupObjectImplicitHelpers();
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();

		var plugin = MockSetupHelper.SetupMockExtremeRolePlugin();
		MockSetupHelper.SetupMockConfig(plugin);

		this.mockClient = MockSetupHelper.SetupAmongUsClientMock();
		this.mockClient.SetupGet(c => c.AmHost).Returns(true);

		this.mockWriter = new Mock<MessageWriter>(IntPtr.Zero);
		this.mockWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.writtenBytes.Add(b));
		this.mockWriter.Setup(w => w.Write(It.IsAny<float>())).Callback((float f) => this.writtenFloats.Add(f));
		this.mockWriter.Setup(w => w.ToByteArray(It.IsAny<bool>())).Returns(new Mock<Il2CppStructArray<byte>>(IntPtr.Zero).Object);
		this.mockClient.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
			.Returns(this.mockWriter.Object);

		var mockWriterGet = new Mock<Hazel.MockMessageWriterGetHelper>();
		mockWriterGet.Setup(h => h.Invoke(It.IsAny<SendOption>())).Returns(this.mockWriter.Object);
		Hazel.MockMessageWriterGetHelper.Instance = mockWriterGet.Object;

		this.mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		this.mockLocalPlayer.SetupGet(p => p.PlayerId).Returns(localPlayerId);
		this.mockLocalPlayer.SetupGet(p => p.CanMove).Returns(true);

		this.mockLocalPlayerData = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		this.mockLocalPlayerData.SetupGet(d => d.PlayerId).Returns(localPlayerId);
		this.mockLocalPlayerData.SetupGet(d => d.Object).Returns(this.mockLocalPlayer.Object);
		this.mockLocalPlayerData.SetupGet(d => d.IsDead).Returns(false);
		this.mockLocalPlayerData.SetupGet(d => d.Disconnected).Returns(false);

		var mockTasksList = new Mock<Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo.TaskInfo>>(IntPtr.Zero);
		mockTasksList.SetupGet(l => l.Count).Returns(0);
		this.mockLocalPlayerData.SetupGet(d => d.Tasks).Returns(mockTasksList.Object);

		this.mockLocalPlayer.SetupGet(p => p.Data).Returns(this.mockLocalPlayerData.Object);

		this.mockGameData = MockSetupHelper.SetupGameDataMock();

		var mockMeetingHudHelper = new Mock<MockMeetingHudget_InstanceHelper>();
		mockMeetingHudHelper.Setup(x => x.Invoke()).Returns((MeetingHud)null!);
		MockMeetingHudget_InstanceHelper.Instance = mockMeetingHudHelper.Object;

		MockSetupHelper.SetupGameOptionsManagerMock();
		MockSetupHelper.SetupOptionManager();
		MockSetupHelper.SetupTimeHelpers();

		var mockTranslation = MockSetupHelper.SetupDestroyableSingletonMock<TranslationController>();
		mockTranslation
			.Setup(t => t.GetString(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns((string id, string defaultStr, Il2CppSystem.Object[] parts) => !string.IsNullOrEmpty(defaultStr) ? defaultStr : id);

		SetupConstantsAndPhysicsMocks();

		var anythingBetweenTarget = typeof(PhysicsHelpers).GetMethod(
			nameof(PhysicsHelpers.AnythingBetween),
			new[] { typeof(Vector2), typeof(Vector2), typeof(int), typeof(bool) })!;
		this.anythingBetweenHook = new Hook(
			anythingBetweenTarget,
			new AnythingBetweenHook(
				(orig, source, target, layerMask, useTriggers) => false));

		var createCallerTarget = typeof(RPCOperator).GetMethod(
			nameof(RPCOperator.CreateCaller),
			new[] { typeof(uint), typeof(RPCOperator.Command) })!;
		this.createCallerHook = new Hook(createCallerTarget, new CreateCallerHook(this.GetCreateCallerHook));

		var rpcWriteByteTarget = typeof(RPCOperator.RpcCaller).GetMethod(nameof(RPCOperator.RpcCaller.WriteByte))!;
		this.rpcWriteByteHook = new Hook(rpcWriteByteTarget, new RpcWriteByteHook(this.GetRpcWriteByteHook));

		var rpcDisposeTarget = typeof(RPCOperator.RpcCaller).GetMethod(nameof(RPCOperator.RpcCaller.Dispose))!;
		this.rpcDisposeHook = new Hook(rpcDisposeTarget, new RpcDisposeHook(this.GetRpcDisposeHook));

		var cleanDeadBodyTarget = typeof(RPCOperator).GetMethod(
			nameof(RPCOperator.CleanDeadBody),
			new[] { typeof(byte) })!;
		this.cleanDeadBodyHook = new Hook(cleanDeadBodyTarget, new CleanDeadBodyHook(this.GetCleanDeadBodyHook));

		ExtremeRoleManager.GameRole.Clear();
	}

	public void Dispose()
	{
		this.anythingBetweenHook.Dispose();
		this.createCallerHook.Dispose();
		this.rpcWriteByteHook.Dispose();
		this.rpcDisposeHook.Dispose();
		this.cleanDeadBodyHook.Dispose();
	}

	private static void SetupConstantsAndPhysicsMocks()
	{
		if (UnityEngine.MockLayerMaskop_ImplicitHelper.Instance == null)
		{
			var mockImplicit = new Mock<UnityEngine.MockLayerMaskop_ImplicitHelper>();
			mockImplicit.Setup(m => m.Invoke(It.IsAny<LayerMask>())).Returns(1);
			UnityEngine.MockLayerMaskop_ImplicitHelper.Instance = mockImplicit.Object;
		}

		if (MockConstantsget_PlayersOnlyMaskHelper.Instance == null)
		{
			var mockMask = new Mock<MockConstantsget_PlayersOnlyMaskHelper>();
			mockMask.Setup(m => m.Invoke()).Returns(1);
			MockConstantsget_PlayersOnlyMaskHelper.Instance = mockMask.Object;
		}

		if (MockConstantsget_ShipAndObjectsMaskHelper.Instance == null)
		{
			var mockMask = new Mock<MockConstantsget_ShipAndObjectsMaskHelper>();
			mockMask.Setup(m => m.Invoke()).Returns(new LayerMask());
			MockConstantsget_ShipAndObjectsMaskHelper.Instance = mockMask.Object;
		}

		if (UnityEngine.MockPhysics2DOverlapCircleAllHelper.Instance == null)
		{
			var mockOverlap = new Mock<UnityEngine.MockPhysics2DOverlapCircleAllHelper>();
			mockOverlap.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
				.Returns(Array.Empty<Collider2D>());
			UnityEngine.MockPhysics2DOverlapCircleAllHelper.Instance = mockOverlap.Object;
		}
	}

	private static void InitializeRole(Junker role)
	{
		role.CreateRoleAllOption();
		role.Initialize();

		ExtremeRoleManager.GameRole[localPlayerId] = role;
	}

	private static void SetPrivateField(object target, string name, object value)
	{
		var field = target.GetType().GetField(
			name, BindingFlags.NonPublic | BindingFlags.Instance);
		field?.SetValue(target, value);
	}

	private static float GetPrivateFloatField(object target, string name)
	{
		var field = target.GetType().GetField(
			name, BindingFlags.NonPublic | BindingFlags.Instance);
		Assert.NotNull(field);
		return (float)field.GetValue(target)!;
	}

	private static byte GetPrivateByteField(object target, string name)
	{
		var field = target.GetType().GetField(
			name, BindingFlags.NonPublic | BindingFlags.Instance);
		Assert.NotNull(field);
		return (byte)field.GetValue(target)!;
	}

	private void SetupNoDeadBodyInRange()
	{
		var mockOverlap = new Mock<UnityEngine.MockPhysics2DOverlapCircleAllHelper>();
		mockOverlap.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(Array.Empty<Collider2D>());
		UnityEngine.MockPhysics2DOverlapCircleAllHelper.Instance = mockOverlap.Object;
	}

	// 範囲内に未通報の死体 (ParentId = deadBodyOwnerId) がある状態を作る
	private void SetupDeadBodyInRange()
	{
		var mockCollider = new Mock<Collider2D>(IntPtr.Zero);
		mockCollider.Setup(c => c.CompareTag("DeadBody")).Returns(true);

		var mockDeadBody = new Mock<DeadBody>(IntPtr.Zero);
		mockDeadBody.SetupGet(d => d.Reported).Returns(false);
		mockDeadBody.SetupGet(d => d.TruePosition).Returns(Vector2.zero);
		mockDeadBody.SetupGet(d => d.ParentId).Returns(deadBodyOwnerId);

		mockCollider.Setup(c => c.GetComponent<DeadBody>()).Returns(mockDeadBody.Object);

		var mockOverlap = new Mock<UnityEngine.MockPhysics2DOverlapCircleAllHelper>();
		mockOverlap.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new[] { mockCollider.Object });
		UnityEngine.MockPhysics2DOverlapCircleAllHelper.Instance = mockOverlap.Object;

		var mockDeadBodyOwner = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockDeadBodyOwner.SetupGet(i => i.PlayerId).Returns(deadBodyOwnerId);
		this.mockGameData.Setup(g => g.GetPlayerById(deadBodyOwnerId)).Returns(mockDeadBodyOwner.Object);
	}

	private LiberalMoneyBankSystem CreateRegisteredMoneyBank()
	{
		var option = new Mock<ILiberalOptionLoader>();
		option.Setup(o => o.GetValue<LiberalGlobalSetting, int>(LiberalGlobalSetting.WinMoney)).Returns(100);

		var bank = new LiberalMoneyBankSystem(option.Object);
		ExtremeSystemTypeManager.Instance.TryAdd(LiberalMoneyBankSystem.SystemType, bank);
		return bank;
	}

	// RpcUpdateSystemOnlyHost のホスト側受け取りペイロード: [systemType, ops, playerId, reason, money, boost]
	private void SetupMoneyBankRpcReader(float money, LiberalMoneyHistory.Reason reason)
	{
		var mockReader = new Mock<MessageReader>();
		mockReader.SetupSequence(r => r.ReadByte())
			.Returns((byte)ExtremeSystemType.LiberalMoneyBank)
			.Returns((byte)LiberalMoneyBankSystem.Ops.Add)
			.Returns(localPlayerId)
			.Returns((byte)reason);
		mockReader.SetupSequence(r => r.ReadSingle()).Returns(money).Returns(0f);

		var mockReaderHelper = new Mock<Hazel.MockMessageReaderGetHelper>();
		mockReaderHelper.Setup(g => g.Invoke(It.IsAny<Il2CppStructArray<byte>>()))
			.Returns(mockReader.Object);
		Hazel.MockMessageReaderGetHelper.Instance = mockReaderHelper.Object;
	}

	private RPCOperator.RpcCaller GetCreateCallerHook(CreateCallerOrig orig, uint netId, RPCOperator.Command command)
	{
		this.rpcCallerCommands.Add(command);
		return (RPCOperator.RpcCaller)RuntimeHelpers.GetUninitializedObject(typeof(RPCOperator.RpcCaller));
	}

	private void GetRpcWriteByteHook(RpcWriteByteOrig orig, RPCOperator.RpcCaller self, byte value) { }

	private void GetRpcDisposeHook(RpcDisposeOrig orig, RPCOperator.RpcCaller self) { }

	private void GetCleanDeadBodyHook(CleanDeadBodyOrig orig, byte playerId)
	{
		this.cleanedDeadBodyIds.Add(playerId);
	}

	[Fact]
	public void Initialize_RegistersRoleProperties()
	{
		// Arrange
		var role = new Junker();

		// Act
		InitializeRole(role);

		// Assert
		Assert.True(role.CanKill);
		Assert.False(role.HasTask);
		Assert.Equal(ExtremeRoleType.Liberal, role.Core.Team);
		Assert.Equal("Ju", role.GetRoleTag());
	}

	[Fact]
	public void RoleSpecificInit_LoadsRangeAndMoneyFromOptions()
	{
		// Arrange
		var role = new Junker();
		role.CreateRoleAllOption();

		// Range: min 0.25f step 0.25f -> selection 4 => 1.25f
		// AddMoney: min 0.1f step 0.5f -> selection 14 => 7.1f
		Assert.True(role.Loader.TryGet(Junker.Option.Range, out var rangeOption));
		Assert.NotNull(rangeOption);
		rangeOption.Selection = 4;

		Assert.True(role.Loader.TryGet(Junker.Option.AddMoney, out var moneyOption));
		Assert.NotNull(moneyOption);
		moneyOption.Selection = 14;

		// Act
		role.Initialize();

		// Assert
		Assert.Equal(1.25f, GetPrivateFloatField(role, "range"));
		Assert.Equal(7.1f, GetPrivateFloatField(role, "money"));
	}

	[Fact]
	public void IsActivating_WhenNoDeadBodyInRange_ReturnsFalse()
	{
		// Arrange
		var role = new Junker();
		InitializeRole(role);
		SetPrivateField(role, "activeTargetDeadBodyId", deadBodyOwnerId);
		SetupNoDeadBodyInRange();

		// Act
		bool isActivating = role.IsActivating();

		// Assert
		Assert.False(isActivating);
	}

	[Fact]
	public void IsActivating_WhenDeadBodyMatchesActiveTarget_ReturnsTrue()
	{
		// Arrange
		var role = new Junker();
		InitializeRole(role);
		SetPrivateField(role, "activeTargetDeadBodyId", deadBodyOwnerId);
		SetupDeadBodyInRange();

		// Act
		bool isActivating = role.IsActivating();

		// Assert
		Assert.True(isActivating);
	}

	[Fact]
	public void IsActivating_WhenDeadBodyDiffersFromActiveTarget_ReturnsFalse()
	{
		// Arrange
		var role = new Junker();
		InitializeRole(role);
		SetPrivateField(role, "activeTargetDeadBodyId", activeTargetBodyId);
		SetupDeadBodyInRange();

		// Act
		bool isActivating = role.IsActivating();

		// Assert
		Assert.False(isActivating);
	}

	[Fact]
	public void IsAbilityUse_WhenNoDeadBodyInRange_ReturnsFalseAndResetsTmpTarget()
	{
		// Arrange
		var role = new Junker();
		InitializeRole(role);
		SetPrivateField(role, "tmpTargetDeadBodyId", activeTargetBodyId);
		SetupNoDeadBodyInRange();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
		Assert.Equal(byte.MaxValue, GetPrivateByteField(role, "tmpTargetDeadBodyId"));
	}

	[Fact]
	public void IsAbilityUse_WhenDeadBodyInRangeAndPlayerCanAct_ReturnsTrueAndStoresTarget()
	{
		// Arrange
		var role = new Junker();
		InitializeRole(role);
		SetupDeadBodyInRange();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
		Assert.Equal(deadBodyOwnerId, GetPrivateByteField(role, "tmpTargetDeadBodyId"));
	}

	[Fact]
	public void IsAbilityUse_WhenPlayerDead_ReturnsFalseButKeepsDetectedTarget()
	{
		// Arrange
		var role = new Junker();
		InitializeRole(role);
		this.mockLocalPlayerData.SetupGet(d => d.IsDead).Returns(true);
		SetupDeadBodyInRange();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
		Assert.Equal(deadBodyOwnerId, GetPrivateByteField(role, "tmpTargetDeadBodyId"));
	}

	[Fact]
	public void UseAbility_CopiesDetectedTargetToActiveTargetAndReturnsTrue()
	{
		// Arrange
		var role = new Junker();
		InitializeRole(role);
		SetPrivateField(role, "tmpTargetDeadBodyId", activeTargetBodyId);

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(activeTargetBodyId, GetPrivateByteField(role, "activeTargetDeadBodyId"));
	}

	[Fact]
	public void CleanUp_CleansActiveDeadBodyAndDonatesMoneyToBank()
	{
		// Arrange
		const float lostMoney = 12.5f;

		var bank = CreateRegisteredMoneyBank();
		this.SetupMoneyBankRpcReader(lostMoney, LiberalMoneyHistory.Reason.STRMISS);

		var role = new Junker();
		InitializeRole(role);
		SetPrivateField(role, "activeTargetDeadBodyId", activeTargetBodyId);
		SetPrivateField(role, "money", lostMoney);

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(new[] { RPCOperator.Command.CleanDeadBody }, this.rpcCallerCommands);
		Assert.Equal(new[] { activeTargetBodyId }, this.cleanedDeadBodyIds);
		Assert.Contains((byte)LiberalMoneyHistory.Reason.STRMISS, this.writtenBytes);
		Assert.Contains(lostMoney, this.writtenFloats);
		Assert.Equal(lostMoney, bank.Money);
		Assert.Equal(byte.MaxValue, GetPrivateByteField(role, "activeTargetDeadBodyId"));
	}

	[Fact]
	public void CreateAbility_CreatesActivatingCountButton()
	{
		// Arrange
		SetupSpriteCacheMock();
		SetupHudManagerMock();

		var role = new Junker();
		InitializeRole(role);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		Assert.IsType<ActivatingCountBehavior>(role.Button.Behavior);
	}

	private static void SetupSpriteCacheMock()
	{
		string spriteKey = $"{ObjectPath.CrackerCrack}115";
		if (!LruCache<string, Sprite>.TryGetValue(spriteKey, out _))
		{
			var mockSprite = new Mock<Sprite>(IntPtr.Zero);
			LruCache<string, Sprite>.Add(spriteKey, mockSprite.Object);
		}
	}

	private static void SetupHudManagerMock()
	{
		if (MockVector3get_oneHelper.Instance == null)
		{
			var mockOne = new Mock<MockVector3get_oneHelper>();
			mockOne.Setup(x => x.Invoke()).Returns(new Vector3(1f, 1f, 1f));
			MockVector3get_oneHelper.Instance = mockOne.Object;
		}

		var mockGridArrange = new Mock<GridArrange>(IntPtr.Zero);
		mockGridArrange.Setup(g => g.ArrangeChilds());

		var field = typeof(ExtremeRoles.Extension.Manager.HudManagerExtension).GetField("cachedArrange", BindingFlags.NonPublic | BindingFlags.Static);
		field?.SetValue(null, mockGridArrange.Object);

		var mockGameObject = new Mock<GameObject>(IntPtr.Zero);
		mockGameObject.Setup(g => g.SetActive(It.IsAny<bool>()));

		var mockParentGameObject = new Mock<GameObject>(IntPtr.Zero);
		mockParentGameObject.Setup(g => g.GetComponent<GridArrange>()).Returns(mockGridArrange.Object);
		var mockParentTransform = new Mock<Transform>(IntPtr.Zero);
		mockParentTransform.Setup(t => t.gameObject).Returns(mockParentGameObject.Object);

		var mockTransform = new Mock<Transform>(IntPtr.Zero);
		mockTransform.Setup(t => t.parent).Returns(mockParentTransform.Object);
		mockTransform.Setup(t => t.FindChild(It.IsAny<string>())).Returns((Transform)null!);

		var mockMaterial = new Mock<Material>(IntPtr.Zero);
		mockMaterial.Setup(m => m.SetFloat(It.IsAny<string>(), It.IsAny<float>()));

		var mockSpriteRenderer = new Mock<SpriteRenderer>(IntPtr.Zero);
		mockSpriteRenderer.SetupProperty(s => s.sprite);
		mockSpriteRenderer.SetupProperty(s => s.color);
		mockSpriteRenderer.SetupProperty(s => s.enabled);
		mockSpriteRenderer.SetupGet(s => s.material).Returns(mockMaterial.Object);

		var mockLabelText = new Mock<TMPro.TextMeshPro>(IntPtr.Zero);
		mockLabelText.SetupProperty(t => t.color);
		mockLabelText.SetupProperty(t => t.fontMaterial);
		mockLabelText.SetupProperty(t => t.text);

		var mockCoolText = new Mock<TMPro.TextMeshPro>(IntPtr.Zero);
		mockCoolText.SetupProperty(t => t.color);
		mockCoolText.SetupProperty(t => t.enableWordWrapping);
		mockCoolText.SetupProperty(t => t.text);
		mockCoolText.SetupGet(t => t.gameObject).Returns(mockGameObject.Object);
		mockCoolText.SetupGet(t => t.transform).Returns(mockTransform.Object);

		var mockPersistentCallGroup = new Mock<PersistentCallGroup>(IntPtr.Zero);
		var mockOnClick = new Mock<UnityEngine.UI.Button.ButtonClickedEvent>(IntPtr.Zero);
		mockOnClick.SetupGet(e => e.m_PersistentCalls).Returns(mockPersistentCallGroup.Object);

		var mockPassiveButton = new Mock<PassiveButton>(IntPtr.Zero);
		mockPassiveButton.SetupGet(p => p.OnClick).Returns(mockOnClick.Object);

		var mockKillButton = new Mock<KillButton>(IntPtr.Zero);
		mockKillButton.SetupGet(b => b.transform).Returns(mockTransform.Object);
		mockKillButton.SetupGet(b => b.gameObject).Returns(mockGameObject.Object);
		mockKillButton.SetupGet(b => b.graphic).Returns(mockSpriteRenderer.Object);
		mockKillButton.SetupGet(b => b.buttonLabelText).Returns(mockLabelText.Object);
		mockKillButton.SetupGet(b => b.cooldownTimerText).Returns(mockCoolText.Object);
		mockKillButton.Setup(b => b.GetComponent<PassiveButton>()).Returns(mockPassiveButton.Object);
		mockKillButton.SetupGet(b => b.isActiveAndEnabled).Returns(true);

		var mockUseButton = new Mock<UseButton>(IntPtr.Zero);
		mockUseButton.SetupGet(b => b.buttonLabelText).Returns(mockLabelText.Object);
		mockUseButton.SetupGet(b => b.transform).Returns(mockTransform.Object);

		var hudMock = MockSetupHelper.SetupDestroyableSingletonMock<HudManager>();
		hudMock.SetupGet(h => h.KillButton).Returns(mockKillButton.Object);
		hudMock.SetupGet(h => h.UseButton).Returns(mockUseButton.Object);

		var mockInstantiate5 = new Mock<MockObjectInstantiateHelper5>();
		mockInstantiate5.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns((UnityEngine.Object original, Transform parent) => original);
		MockObjectInstantiateHelper5.Instance = mockInstantiate5.Object;

		var mockInstantiate10 = new Mock<MockObjectInstantiateHelper10>();
		mockInstantiate10.Setup(x => x.Invoke(It.IsAny<UnityEngine.Object>(), It.IsAny<Transform>()))
			.Returns((UnityEngine.Object original, Transform parent) => original);
		MockObjectInstantiateHelper10.Instance = mockInstantiate10.Object;

		var mockUnityActionImplicit = new Mock<MockUnityActionop_ImplicitHelper>();
		mockUnityActionImplicit.Setup(x => x.Invoke(It.IsAny<Action>()))
			.Returns((Action action) => action != null ? new UnityAction(IntPtr.Zero) : null!);
		MockUnityActionop_ImplicitHelper.Instance = mockUnityActionImplicit.Object;
	}
}
