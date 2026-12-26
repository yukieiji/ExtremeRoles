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
using ExtremeRoles.Roles.API.Interface;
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

	private delegate Il2CppSystem.Type TypeFromPointerInternalOrig(IntPtr classPointer, string typeName, bool throwOnFailure);
	private delegate Il2CppSystem.Type TypeFromPointerInternalHook(TypeFromPointerInternalOrig orig, IntPtr classPointer, string typeName, bool throwOnFailure);

	private const byte localPlayerId = 1;
	private const byte deadBodyOwnerId = 10;
	private const byte activeTargetBodyId = 5;

	private readonly Hook anythingBetweenHook;
	private readonly Hook createCallerHook;
	private readonly Hook rpcWriteByteHook;
	private readonly Hook rpcDisposeHook;
	private readonly Hook cleanDeadBodyHook;
	private readonly Hook typeFromPointerInternalHook;

	private readonly Mock<AmongUsClient> mockClient;
	private readonly Mock<PlayerControl> mockLocalPlayer;
	private readonly Mock<NetworkedPlayerInfo> mockLocalPlayerData;
	private readonly Mock<MessageWriter> mockWriter;
	private readonly Mock<GameData> mockGameData;

	// このクラスが上書きする静的モック状態のクラス構築時値 (Dispose で復元する)
	private readonly MockMessageWriterGetHelper? previousMessageWriterGetHelper;
	private readonly MockMessageReaderGetHelper? previousMessageReaderGetHelper;
	private readonly MockPlayerControlget_LocalPlayerHelper? previousLocalPlayerHelper;
	private readonly MockMeetingHudget_InstanceHelper? previousMeetingHudHelper;
	private readonly MockPhysics2DOverlapCircleAllHelper? previousOverlapCircleAllHelper;
	private readonly MockObjectInstantiateHelper5? previousInstantiateHelper5;
	private readonly MockObjectInstantiateHelper10? previousInstantiateHelper10;
	private readonly MockUnityActionop_ImplicitHelper? previousUnityActionopImplicitHelper;
	private readonly object? previousCachedArrange;

	private readonly List<RPCOperator.Command> rpcCallerCommands = [];
	private readonly List<byte> cleanedDeadBodyIds = [];
	private readonly List<byte> writtenBytes = [];
	private readonly List<float> writtenFloats = [];

	public JunkerTests()
	{
		// 上書き対象の静的モック状態を捕捉する (所有しない状態を null 化すると
		// 並列実行中の別コレクションのテストを壊すため、Dispose ではこの値へ戻す)
		this.previousMessageWriterGetHelper = MockMessageWriterGetHelper.Instance;
		this.previousMessageReaderGetHelper = MockMessageReaderGetHelper.Instance;
		this.previousLocalPlayerHelper = MockPlayerControlget_LocalPlayerHelper.Instance;
		this.previousMeetingHudHelper = MockMeetingHudget_InstanceHelper.Instance;
		this.previousOverlapCircleAllHelper = MockPhysics2DOverlapCircleAllHelper.Instance;
		this.previousInstantiateHelper5 = MockObjectInstantiateHelper5.Instance;
		this.previousInstantiateHelper10 = MockObjectInstantiateHelper10.Instance;
		this.previousUnityActionopImplicitHelper = MockUnityActionop_ImplicitHelper.Instance;

		var cachedArrangeField = typeof(ExtremeRoles.Extension.Manager.HudManagerExtension)
			.GetField("cachedArrange", BindingFlags.NonPublic | BindingFlags.Static);
		Assert.NotNull(cachedArrangeField);
		this.previousCachedArrange = cachedArrangeField.GetValue(null);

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

		var mockWriterGet = new Mock<MockMessageWriterGetHelper>();
		mockWriterGet.Setup(h => h.Invoke(It.IsAny<SendOption>())).Returns(this.mockWriter.Object);
		MockMessageWriterGetHelper.Instance = mockWriterGet.Object;

		MockPlayerControlget_LocalPlayerHelper.Instance = null!;
		this.mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		this.mockLocalPlayer.SetupGet(p => p.PlayerId).Returns(localPlayerId);
		this.mockLocalPlayer.SetupGet(p => p.CanMove).Returns(true);
		this.mockLocalPlayer.Setup(p => p.GetTruePosition()).Returns(Vector2.zero);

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

		setupConstantsMocks();
		setupNoDeadBodyInRange();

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
		this.createCallerHook = new Hook(createCallerTarget, new CreateCallerHook(this.getCreateCallerHook));

		var rpcWriteByteTarget = typeof(RPCOperator.RpcCaller).GetMethod(nameof(RPCOperator.RpcCaller.WriteByte))!;
		this.rpcWriteByteHook = new Hook(rpcWriteByteTarget, new RpcWriteByteHook(this.getRpcWriteByteHook));

		var rpcDisposeTarget = typeof(RPCOperator.RpcCaller).GetMethod(nameof(RPCOperator.RpcCaller.Dispose))!;
		this.rpcDisposeHook = new Hook(rpcDisposeTarget, new RpcDisposeHook(this.getRpcDisposeHook));

		var cleanDeadBodyTarget = typeof(RPCOperator).GetMethod(
			nameof(RPCOperator.CleanDeadBody),
			new[] { typeof(byte) })!;
		this.cleanDeadBodyHook = new Hook(cleanDeadBodyTarget, new CleanDeadBodyHook(this.getCleanDeadBodyHook));

		var typeFromPointerTarget = typeof(Il2CppInterop.Runtime.Il2CppType).GetMethod(
			"TypeFromPointerInternal",
			BindingFlags.NonPublic | BindingFlags.Static)!;
		this.typeFromPointerInternalHook = new Hook(
			typeFromPointerTarget,
			new TypeFromPointerInternalHook((orig, classPointer, typeName, throwOnFailure) =>
			{
				if (classPointer == IntPtr.Zero)
				{
					return new Mock<Il2CppSystem.Type>(IntPtr.Zero).Object;
				}
				return orig(classPointer, typeName, throwOnFailure);
			}));

		ExtremeRoleManager.GameRole.Clear();
	}

	public void Dispose()
	{
		this.anythingBetweenHook.Dispose();
		this.createCallerHook.Dispose();
		this.rpcWriteByteHook.Dispose();
		this.rpcDisposeHook.Dispose();
		this.cleanDeadBodyHook.Dispose();
		this.typeFromPointerInternalHook.Dispose();

		// Annihilate: クラス構築時捕捉した静的モック状態を復元する
		MockMessageWriterGetHelper.Instance = this.previousMessageWriterGetHelper!;
		MockMessageReaderGetHelper.Instance = this.previousMessageReaderGetHelper!;
		MockPlayerControlget_LocalPlayerHelper.Instance = this.previousLocalPlayerHelper!;
		MockMeetingHudget_InstanceHelper.Instance = this.previousMeetingHudHelper!;
		MockPhysics2DOverlapCircleAllHelper.Instance = this.previousOverlapCircleAllHelper!;
		MockObjectInstantiateHelper5.Instance = this.previousInstantiateHelper5!;
		MockObjectInstantiateHelper10.Instance = this.previousInstantiateHelper10!;
		MockUnityActionop_ImplicitHelper.Instance = this.previousUnityActionopImplicitHelper!;

		var cachedArrangeField = typeof(ExtremeRoles.Extension.Manager.HudManagerExtension)
			.GetField("cachedArrange", BindingFlags.NonPublic | BindingFlags.Static);
		Assert.NotNull(cachedArrangeField);
		cachedArrangeField.SetValue(null, this.previousCachedArrange);

		// 復元対象外 (意図的): LruCache のスプライトキャッシュは共有キャッシュで他クラスも追加/参照する。
		// LiberalMoneyHistory.history (静的Queue) も ScapeactorTests 等の他テストが同じく生産し、
		// 下流の LiberalMoneyHistoryTests は自身の投入分を排出して検証するため触らない。
		// DestroyableSingleton 系は各クラス ctor が毎回上書きする共有状態、
		// MockVector3get_oneHelper は他クラス (当クラス含む) も null の時のみ設定する共有状態のため対象外。

		ExtremeRoleManager.GameRole.Clear();
	}

	private static void setupConstantsMocks()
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
	}

	// GetDeadBodyInfo の範囲判定に当たり死体を掛けない既定状態 (OverlapCircleAll 空)
	private static void setupNoDeadBodyInRange()
	{
		var mockOverlap = new Mock<MockPhysics2DOverlapCircleAllHelper>();
		mockOverlap.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(Array.Empty<Collider2D>());
		MockPhysics2DOverlapCircleAllHelper.Instance = mockOverlap.Object;
	}

	private static void initializeRole(Junker role)
	{
		role.CreateRoleAllOption();
		role.Initialize();

		ExtremeRoleManager.GameRole[localPlayerId] = role;
	}

	private static void setPrivateField(object target, string name, object value)
	{
		var field = target.GetType().GetField(
			name, BindingFlags.NonPublic | BindingFlags.Instance);
		Assert.NotNull(field);
		field.SetValue(target, value);
	}

	private static T getPrivateField<T>(object target, string name)
	{
		var field = target.GetType().GetField(
			name, BindingFlags.NonPublic | BindingFlags.Instance);
		Assert.NotNull(field);
		var value = field.GetValue(target);
		Assert.NotNull(value);
		return (T)value;
	}

	// 範囲内に未通報の死体 (ParentId = deadBodyOwnerId) がある状態を作る
	private void setupDeadBodyInRange()
	{
		var mockCollider = new Mock<Collider2D>(IntPtr.Zero);
		mockCollider.Setup(c => c.CompareTag("DeadBody")).Returns(true);

		var mockDeadBody = new Mock<DeadBody>(IntPtr.Zero);
		mockDeadBody.SetupGet(d => d.Reported).Returns(false);
		mockDeadBody.SetupGet(d => d.TruePosition).Returns(Vector2.zero);
		mockDeadBody.SetupGet(d => d.ParentId).Returns(deadBodyOwnerId);

		mockCollider.Setup(c => c.GetComponent<DeadBody>()).Returns(mockDeadBody.Object);

		var mockOverlap = new Mock<MockPhysics2DOverlapCircleAllHelper>();
		mockOverlap.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new[] { mockCollider.Object });
		MockPhysics2DOverlapCircleAllHelper.Instance = mockOverlap.Object;

		var mockDeadBodyOwner = new Mock<NetworkedPlayerInfo>(IntPtr.Zero);
		mockDeadBodyOwner.SetupGet(i => i.PlayerId).Returns(deadBodyOwnerId);
		this.mockGameData.Setup(g => g.GetPlayerById(deadBodyOwnerId)).Returns(mockDeadBodyOwner.Object);
	}

	private LiberalMoneyBankSystem createRegisteredMoneyBank()
	{
		var option = new Mock<ILiberalOptionLoader>();
		option.Setup(o => o.GetValue<LiberalGlobalSetting, int>(LiberalGlobalSetting.WinMoney)).Returns(100);

		var bank = new LiberalMoneyBankSystem(option.Object);
		ExtremeSystemTypeManager.Instance.TryAdd(LiberalMoneyBankSystem.SystemType, bank);
		return bank;
	}

	// RpcUpdateSystemOnlyHost のホスト側受け取りペイロード: [systemType, ops, playerId, reason, money, boost]
	private void setupMoneyBankRpcReader(float money, LiberalMoneyHistory.Reason reason)
	{
		var mockReader = new Mock<MessageReader>();
		mockReader.SetupSequence(r => r.ReadByte())
			.Returns((byte)ExtremeSystemType.LiberalMoneyBank)
			.Returns((byte)LiberalMoneyBankSystem.Ops.Add)
			.Returns(localPlayerId)
			.Returns((byte)reason);
		mockReader.SetupSequence(r => r.ReadSingle()).Returns(money).Returns(0f);

		var mockReaderHelper = new Mock<MockMessageReaderGetHelper>();
		mockReaderHelper.Setup(g => g.Invoke(It.IsAny<Il2CppStructArray<byte>>()))
			.Returns(mockReader.Object);
		MockMessageReaderGetHelper.Instance = mockReaderHelper.Object;
	}

	private RPCOperator.RpcCaller getCreateCallerHook(CreateCallerOrig orig, uint netId, RPCOperator.Command command)
	{
		this.rpcCallerCommands.Add(command);
		return (RPCOperator.RpcCaller)RuntimeHelpers.GetUninitializedObject(typeof(RPCOperator.RpcCaller));
	}

	private void getRpcWriteByteHook(RpcWriteByteOrig orig, RPCOperator.RpcCaller self, byte value)
	{
	}

	private void getRpcDisposeHook(RpcDisposeOrig orig, RPCOperator.RpcCaller self)
	{
	}

	private void getCleanDeadBodyHook(CleanDeadBodyOrig orig, byte playerId)
	{
		this.cleanedDeadBodyIds.Add(playerId);
	}

	[Fact]
	public void Initialize_RegistersRoleProperties()
	{
		// Arrange
		var role = new Junker();

		// Act
		initializeRole(role);

		// Assert
		Assert.True(role.CanKill);
		Assert.False(role.HasTask);
		Assert.Equal(ExtremeRoleType.Liberal, role.Core.Team);
		Assert.Equal("Ju", role.GetRoleTag());

		// CreateSpecificOption で登録される能力系オプションの既定値
		// (ability count: 既定2, ActiveTime: 既定5.0f)
		Assert.Equal(2, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(5.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime));
	}

	[Fact]
	public void RoleSpecificInit_LoadsRangeAndMoneyFromOptions()
	{
		// Arrange
		var role = new Junker();
		role.CreateRoleAllOption();

		// Range: min 0.25f step 0.25f -> selection 4 => 1.25f
		// AddMoney: min 0.5f step 0.5f -> selection 14 => 7.5f
		Assert.True(role.Loader.TryGet(Junker.Option.Range, out var rangeOption));
		Assert.NotNull(rangeOption);
		rangeOption.Selection = 4;

		Assert.True(role.Loader.TryGet(Junker.Option.AddMoney, out var moneyOption));
		Assert.NotNull(moneyOption);
		moneyOption.Selection = 14;

		// Act
		role.Initialize();

		// Assert
		Assert.Equal(1.25f, getPrivateField<float>(role, "range"));
		Assert.Equal(7.5f, getPrivateField<float>(role, "money"));
	}

	[Fact]
	public void IsActivating_WhenNoDeadBodyInRange_ReturnsFalse()
	{
		// Arrange
		var role = new Junker();
		initializeRole(role);
		setPrivateField(role, "activeTargetDeadBodyId", deadBodyOwnerId);
		setupNoDeadBodyInRange();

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
		initializeRole(role);
		setPrivateField(role, "activeTargetDeadBodyId", deadBodyOwnerId);
		setupDeadBodyInRange();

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
		initializeRole(role);
		setPrivateField(role, "activeTargetDeadBodyId", activeTargetBodyId);
		setupDeadBodyInRange();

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
		initializeRole(role);
		setPrivateField(role, "tmpTargetDeadBodyId", activeTargetBodyId);
		setupNoDeadBodyInRange();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
		Assert.Equal(byte.MaxValue, getPrivateField<byte>(role, "tmpTargetDeadBodyId"));
	}

	[Fact]
	public void IsAbilityUse_WhenDeadBodyInRangeAndPlayerCanAct_ReturnsTrueAndStoresTarget()
	{
		// Arrange
		var role = new Junker();
		initializeRole(role);
		setupDeadBodyInRange();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
		Assert.Equal(deadBodyOwnerId, getPrivateField<byte>(role, "tmpTargetDeadBodyId"));
	}

	[Fact]
	public void IsAbilityUse_WhenPlayerDead_ReturnsFalseButKeepsDetectedTarget()
	{
		// Arrange
		var role = new Junker();
		initializeRole(role);
		this.mockLocalPlayerData.SetupGet(d => d.IsDead).Returns(true);
		setupDeadBodyInRange();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
		Assert.Equal(deadBodyOwnerId, getPrivateField<byte>(role, "tmpTargetDeadBodyId"));
	}

	[Fact]
	public void UseAbility_CopiesDetectedTargetToActiveTargetAndReturnsTrue()
	{
		// Arrange
		var role = new Junker();
		initializeRole(role);
		setPrivateField(role, "tmpTargetDeadBodyId", activeTargetBodyId);

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(activeTargetBodyId, getPrivateField<byte>(role, "activeTargetDeadBodyId"));
	}

	[Fact]
	public void CleanUp_CleansActiveDeadBodyAndDonatesMoneyToBank()
	{
		// Arrange
		const float lostMoney = 12.5f;

		var bank = createRegisteredMoneyBank();
		this.setupMoneyBankRpcReader(lostMoney, LiberalMoneyHistory.Reason.STRMISS);

		var role = new Junker();
		initializeRole(role);
		setPrivateField(role, "activeTargetDeadBodyId", activeTargetBodyId);
		setPrivateField(role, "money", lostMoney);

		// Act
		role.CleanUp();

		// Assert
		// 死体クリーンアップは能動ターゲットに対してのみ発行される
		Assert.Equal(new[] { RPCOperator.Command.CleanDeadBody }, this.rpcCallerCommands);
		Assert.Equal(new[] { activeTargetBodyId }, this.cleanedDeadBodyIds);

		// 送信ペイロード: [systemType, Ops.Add, playerId, reason] + [money, boost]
		// (完全一致は createWriter の systemType バイト先行フレーミングに依存。
		//  フレーミング変更時は ScapeactorTests 側の期待値も併せて修正すること)
		Assert.Equal(
			new byte[]
			{
				(byte)ExtremeSystemType.LiberalMoneyBank,
				(byte)LiberalMoneyBankSystem.Ops.Add,
				localPlayerId,
				(byte)LiberalMoneyHistory.Reason.STRMISS,
			},
			this.writtenBytes);
		Assert.Equal(new[] { lostMoney, 0f }, this.writtenFloats);

		// ホスト側 UpdateSystem 経路が登録済み銀行に到達することを確認 (金額自体は上のペイロードアサートで検証済み)
		Assert.Equal(lostMoney, bank.Money);

		// 能動ターゲットは解除される
		Assert.Equal(byte.MaxValue, getPrivateField<byte>(role, "activeTargetDeadBodyId"));
	}

	[Fact]
	public void CreateAbility_CreatesActivatingCountButton()
	{
		// Arrange
		setupSpriteCacheMock();
		setupHudManagerMock();

		var role = new Junker();
		initializeRole(role);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		var behavior = Assert.IsType<ActivatingCountBehavior>(role.Button.Behavior);
		// CreateAbilityCountOption の defaultActiveTime (5.0f) が RoleAbilityInit 経由で挙動に反映される
		Assert.Equal(5.0f, behavior.ActiveTime);
	}

	// Junker.ResetOnMeetingStart / ResetOnMeetingEnd は状態変更を伴わない no-op のため検証対象としない
	// (doc/dev/TESTING.md「無意味なテストの絶対禁止」)

	private static void setupSpriteCacheMock()
	{
		var mockSprite = new Mock<Sprite>(IntPtr.Zero);
		var mockAssetBundle = new Mock<AssetBundle>(IntPtr.Zero);
		mockAssetBundle.Setup(b => b.LoadAsset(It.IsAny<string>(), It.IsAny<Il2CppSystem.Type>()))
			.Returns(mockSprite.Object);

		var field = typeof(UnityObjectLoader).GetField(
			"cachedBundle",
			BindingFlags.NonPublic | BindingFlags.Static);
		Assert.NotNull(field);
		if (field.GetValue(null) is Dictionary<string, AssetBundle> dict)
		{
			dict[ObjectPath.GetRoleAssetPath(ExtremeRoleId.Junker)] = mockAssetBundle.Object;
		}
	}

	private static void setupHudManagerMock()
	{
		if (MockVector3get_oneHelper.Instance == null)
		{
			var mockOne = new Mock<MockVector3get_oneHelper>();
			mockOne.Setup(x => x.Invoke()).Returns(new Vector3(1f, 1f, 1f));
			MockVector3get_oneHelper.Instance = mockOne.Object;
		}

		var mockGridArrange = new Mock<GridArrange>(IntPtr.Zero);
		mockGridArrange.Setup(g => g.ArrangeChilds());

		var cachedArrangeField = typeof(ExtremeRoles.Extension.Manager.HudManagerExtension)
			.GetField("cachedArrange", BindingFlags.NonPublic | BindingFlags.Static);
		Assert.NotNull(cachedArrangeField);
		cachedArrangeField.SetValue(null, mockGridArrange.Object);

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
