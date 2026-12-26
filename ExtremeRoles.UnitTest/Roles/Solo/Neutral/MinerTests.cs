using System;
using System.Collections.Generic;
using System.Reflection;

using AmongUs.GameOptions;
using Hazel;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.ExtremeShipStatus;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MinerTests : IDisposable
{
	private static readonly FieldInfo minesField = typeof(Miner)
		.GetField("mines", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo noneActiveMineField = typeof(Miner)
		.GetField("noneActiveMine", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo timerField = typeof(Miner)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo mineIdField = typeof(Miner)
		.GetField("mineId", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate Transform GetTransformOrig(Component self);
	private delegate Transform GetTransformHook(GetTransformOrig orig, Component self);
	private delegate GameObject GetGameObjectOrig(Component self);
	private delegate GameObject GetGameObjectHook(GetGameObjectOrig orig, Component self);
	private delegate float GetMagnitudeOrig(ref Vector2 self);
	private delegate float GetMagnitudeHook(GetMagnitudeOrig orig, ref Vector2 self);

	private readonly RoleTestContext context;

	public MinerTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedSprite(ObjectPath.MinerSetMine);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Miner);
		Miner role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Miner.MinerOption, bool>(Miner.MinerOption.LinkingAllVent));
		Assert.Equal(2.0f, role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityActiveTime), 1);
		Assert.Equal(1.8f, role.Loader.GetValue<Miner.MinerOption, float>(Miner.MinerOption.MineKillRange), 1);
		Assert.True(role.Loader.GetValue<Miner.MinerOption, bool>(Miner.MinerOption.ShowKillLog));
	}

	[Fact]
	public void IsAbilityUse_WhenInitialized_ReturnsTrue()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		role.CreateAbility();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(canUse);
	}

	[Fact(Skip = "Headless IL2CPP limitation: Miner.setMine calls new GameObject().transform")]
	public void UseAbility_WhenShowAnotherPlayerEnabled_SendsSetMineRpcAndSetsNoneActiveMine()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.CanShowMine, 1);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.AnotherPlayerShowMode, 1);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.ShowKillLog, 0);
		role.Initialize();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.NotNull(noneActiveMineField.GetValue(role));
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.MinerHandle,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)Miner.MinerRpc.SetMine, (byte)1], this.context.WrittenBytes);
		Assert.Equal([0.0f, 0.0f], this.context.WrittenFloats);
	}

	[Fact]
	public void CleanUp_WhenShowAnotherPlayerEnabled_SendsActiveMineRpcAndIncrementsMineId()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.CanShowMine, 1);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.AnotherPlayerShowMode, 1);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.ShowKillLog, 0);
		role.Initialize();
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.CleanUp();

		// Assert
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.MinerHandle,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal([(byte)Miner.MinerRpc.ActiveMine, (byte)1], this.context.WrittenBytes);
		Assert.Equal(1, (int)mineIdField.GetValue(role)!);
	}

	[Fact]
	public void RpcHandle_WhenMinerMissing_DoesNotModifyExistingMinerMines()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[5] = new MinerMineEffect(IntPtr.Zero);

		Mock<MessageReader> missingMock = new(IntPtr.Zero);
		missingMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Miner.MinerRpc.RemoveMine)
			.Returns((byte)99);
		missingMock.Setup(r => r.ReadInt32()).Returns(5);
		MessageReader missingReader = missingMock.Object;

		// Act
		Miner.RpcHandle(ref missingReader);

		// Assert
		Assert.Single(mines);
		Assert.True(mines.ContainsKey(5));
	}

	[Fact]
	public void RpcHandle_ActiveMine_MovesNoneActiveMineIntoMines()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		MinerMineEffect pendingMine = new(IntPtr.Zero);
		noneActiveMineField.SetValue(role, pendingMine);

		Mock<MessageReader> activeMock = new(IntPtr.Zero);
		activeMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Miner.MinerRpc.ActiveMine)
			.Returns((byte)1);
		activeMock.Setup(r => r.ReadInt32()).Returns(3);
		MessageReader activeReader = activeMock.Object;

		// Act
		Miner.RpcHandle(ref activeReader);

		// Assert
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		Assert.True(mines.TryGetValue(3, out MinerMineEffect? stored));
		Assert.Same(pendingMine, stored);
	}

	[Fact]
	public void RpcHandle_RemoveMine_RemovesExistingMine()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		MinerMineEffect mine = new(IntPtr.Zero);
		Mock<GameObject> mineGo = new(IntPtr.Zero);
		using Hook goHook = new(
			typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!,
			new GetGameObjectHook((orig, self) => ReferenceEquals(self, mine) ? mineGo.Object : orig(self)));
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[5] = mine;

		Mock<MessageReader> removeMock = new(IntPtr.Zero);
		removeMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Miner.MinerRpc.RemoveMine)
			.Returns((byte)1);
		removeMock.Setup(r => r.ReadInt32()).Returns(5);
		MessageReader removeReader = removeMock.Object;

		// Act
		Miner.RpcHandle(ref removeReader);

		// Assert
		Assert.Empty(mines);
	}

	[Fact]
	public void Update_WhenAlivePlayerEntersMineRange_DetonatesKillsAndRemovesMine()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.CanShowMine, 1);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.AnotherPlayerShowMode, 1);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.ShowKillLog, 0);
		role.Initialize();
		role.IntroEndSetUp();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(100f, 100f));
		var (_, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", new Vector3(0.2f, 0f, 0f), false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("Victim");
		victimInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

		MinerMineEffect mine = new(IntPtr.Zero);
		Mock<Transform> mineTransform = new(IntPtr.Zero);
		mineTransform.SetupGet(t => t.position).Returns(new Vector3(0f, 0f, 0f));
		Mock<GameObject> mineGo = new(IntPtr.Zero);
		using Hook transHook = new(
			typeof(Component).GetProperty(nameof(Component.transform))!.GetGetMethod()!,
			new GetTransformHook((orig, self) => ReferenceEquals(self, mine) ? mineTransform.Object : orig(self)));
		using Hook goHook = new(
			typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!,
			new GetGameObjectHook((orig, self) => ReferenceEquals(self, mine) ? mineGo.Object : orig(self)));

		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[0] = mine;
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(mines);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.MinerHandle,
				SendOption.Reliable,
				-1),
			Times.Once);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				SendOption.Reliable,
				-1),
			Times.Once);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ReplaceDeadReason,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Contains((byte)Miner.MinerRpc.RemoveMine, this.context.WrittenBytes);
		Assert.Contains((byte)ExtremeShipStatus.PlayerStatus.Explosion, this.context.WrittenBytes);
	}

	[Fact]
	public void Update_WhenShowKillLogEnabled_KillsVictimAndRequestsPlayerInfo()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.CanShowMine, 0);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.ShowKillLog, 1);
		role.Initialize();
		role.IntroEndSetUp();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(100f, 100f));
		var (_, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", new Vector3(0.2f, 0f, 0f), false, false);
		Mock<NetworkedPlayerInfo.PlayerOutfit> outfit = new(IntPtr.Zero);
		outfit.SetupGet(o => o.PlayerName).Returns("Victim");
		victimInfo.SetupGet(i => i.DefaultOutfit).Returns(outfit.Object);
		Mock<GameData> gameData = this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

		MinerMineEffect mine = new(IntPtr.Zero);
		Mock<Transform> mineTransform = new(IntPtr.Zero);
		mineTransform.SetupGet(t => t.position).Returns(new Vector3(0f, 0f, 0f));
		Mock<GameObject> mineGo = new(IntPtr.Zero);
		using Hook transHook = new(
			typeof(Component).GetProperty(nameof(Component.transform))!.GetGetMethod()!,
			new GetTransformHook((orig, self) => ReferenceEquals(self, mine) ? mineTransform.Object : orig(self)));
		using Hook goHook = new(
			typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!,
			new GetGameObjectHook((orig, self) => ReferenceEquals(self, mine) ? mineGo.Object : orig(self)));

		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[0] = mine;
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(mines);
		gameData.Verify(g => g.GetPlayerById(2), Times.Once);
		Assert.True(this.context.StartRpcCallCount >= 2);
	}

	[Fact]
	public void Update_WhenTargetIsInvincible_DoesNotDetonateMine()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;

		Monika monika = new();
		monika.CreateRoleAllOption();
		this.context.SetOptionSelection(monika.Loader, Monika.Ops.CanSeeTrash, 1);
		Mock<NormalGameOptionsV12> normalOpt = new(IntPtr.Zero);
		normalOpt.SetupGet(o => o.NumEmergencyMeetings).Returns(1);
		Mock<GameOptionsManager> optMgr = new(IntPtr.Zero);
		optMgr.SetupGet(m => m.currentNormalGameOptions).Returns(normalOpt.Object);
		optMgr.SetupGet(m => m.CurrentGameOptions).Returns(GameOptionsManager.Instance.CurrentGameOptions);
		Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
		optHelper.Setup(h => h.Invoke()).Returns(optMgr.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;
		monika.Initialize();
		ExtremeRoleManager.GameRole[2] = monika;
		MonikaTrashSystem trashSystem = ExtremeSystemTypeManager.Instance.CreateOrGet(
			ExtremeSystemType.MonikaTrashSystem,
			() => new MonikaTrashSystem(true));
		Mock<MessageReader> trashReader = new();
		trashReader.SetupSequence(r => r.ReadByte())
			.Returns((byte)MonikaTrashSystem.Ops.AddTrash)
			.Returns((byte)1);
		trashSystem.UpdateSystem(this.context.LocalPlayerMock.Object, trashReader.Object);

		var (_, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Shielded", new Vector3(0.2f, 0f, 0f), false, false);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(100f, 100f));
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, victimInfo.Object);

		MinerMineEffect mine = new(IntPtr.Zero);
		Mock<Transform> mineTransform = new(IntPtr.Zero);
		mineTransform.SetupGet(t => t.position).Returns(new Vector3(0f, 0f, 0f));
		using Hook transHook = new(
			typeof(Component).GetProperty(nameof(Component.transform))!.GetGetMethod()!,
			new GetTransformHook((orig, self) => ReferenceEquals(self, mine) ? mineTransform.Object : orig(self)));
		using Hook magHook = new(
			typeof(Vector2).GetProperty(nameof(Vector2.magnitude))!.GetGetMethod()!,
			new GetMagnitudeHook((GetMagnitudeOrig _, ref Vector2 v) => MathF.Sqrt((v.x * v.x) + (v.y * v.y))));

		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[0] = mine;
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Single(mines);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void Update_WhenTimerReachesZeroAndPlayerOutsideRange_KeepsMineAndSendsNoRpc()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (_, farInfo) = RoleTestContext.CreatePlayerMock(2, "FarPlayer", new Vector3(20f, 0f, 0f), false, false);
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(100f, 100f));
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, farInfo.Object);
		MockVector2get_magnitudeHelper? prevMag = MockVector2get_magnitudeHelper.Instance;
		Mock<MockVector2get_magnitudeHelper> magHelper = new();
		magHelper.Setup(h => h.Invoke(ref It.Ref<Vector2>.IsAny)).Returns((ref Vector2 v) => MathF.Sqrt((v.x * v.x) + (v.y * v.y)));
		MockVector2get_magnitudeHelper.Instance = magHelper.Object;
		try
		{
			MinerMineEffect mine = new(IntPtr.Zero);
			Mock<Transform> mineTransform = new(IntPtr.Zero);
			mineTransform.SetupGet(t => t.position).Returns(new Vector3(0f, 0f, 0f));
			using Hook transHook = new(
				typeof(Component).GetProperty(nameof(Component.transform))!.GetGetMethod()!,
				new GetTransformHook((orig, self) => ReferenceEquals(self, mine) ? mineTransform.Object : orig(self)));
			using Hook magHook = new(
				typeof(Vector2).GetProperty(nameof(Vector2.magnitude))!.GetGetMethod()!,
				new GetMagnitudeHook((GetMagnitudeOrig _, ref Vector2 v) => MathF.Sqrt((v.x * v.x) + (v.y * v.y))));

			Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
			mines[0] = mine;
			timerField.SetValue(role, 0.0f);
			this.context.ResetRpcBuffers();

			// Act
			role.Update(this.context.LocalPlayerMock.Object);

			// Assert
			Assert.Single(mines);
			Assert.Equal(0, this.context.StartRpcCallCount);
		}
		finally
		{
			MockVector2get_magnitudeHelper.Instance = prevMag!;
		}
	}

	[Fact]
	public void Update_WhenOutsideTaskPhase_ResetsTimer()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		timerField.SetValue(role, 0.0f);
		this.context.SetProgressState(GameProgressSystem.Progress.None);

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		float timerAfter = (float)timerField.GetValue(role)!;
		Assert.True(timerAfter > 0.0f);
	}

	[Fact]
	public void Update_WhenTimerPositive_DecrementsTimerWithoutSendingRpc()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		float timerAfterTick = (float)timerField.GetValue(role)!;
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.True(timerAfterTick < 20.0f);
	}

	[Fact]
	public void Update_WhenTimerZeroAndMinesEmpty_DoesNotSendRpc()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		timerField.SetValue(role, 0.0f);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void RpcHandle_RemoveMine_WhenMineGameObjectIsNull_ReturnsWithoutRemoving()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		MinerMineEffect mine = new(IntPtr.Zero);
		using Hook goHook = new(
			typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!,
			new GetGameObjectHook((orig, self) => ReferenceEquals(self, mine) ? null! : orig(self)));
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[0] = mine;

		Mock<MessageReader> removeMock = new(IntPtr.Zero);
		removeMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Miner.MinerRpc.RemoveMine)
			.Returns((byte)1);
		removeMock.Setup(r => r.ReadInt32()).Returns(0);
		MessageReader removeReader = removeMock.Object;

		// Act
		Miner.RpcHandle(ref removeReader);

		// Assert
		Assert.Single(mines);
		Assert.True(mines.ContainsKey(0));
	}

	[Fact]
	public void AllReset_RemovesAllMines()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		MinerMineEffect mine = new(IntPtr.Zero);
		Mock<GameObject> mineGo = new(IntPtr.Zero);
		using Hook goHook = new(
			typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!,
			new GetGameObjectHook((orig, self) => ReferenceEquals(self, mine) ? mineGo.Object : orig(self)));
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[0] = mine;

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(mines);
	}

	[Fact]
	public void ExiledAction_RemovesAllMines()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		MinerMineEffect mine = new(IntPtr.Zero);
		Mock<GameObject> mineGo = new(IntPtr.Zero);
		using Hook goHook = new(
			typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!,
			new GetGameObjectHook((orig, self) => ReferenceEquals(self, mine) ? mineGo.Object : orig(self)));
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[0] = mine;

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(mines);
	}

	[Fact]
	public void RolePlayerKilledAction_RemovesAllMines()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);
		MinerMineEffect mine = new(IntPtr.Zero);
		Mock<GameObject> mineGo = new(IntPtr.Zero);
		using Hook goHook = new(
			typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!,
			new GetGameObjectHook((orig, self) => ReferenceEquals(self, mine) ? mineGo.Object : orig(self)));
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[0] = mine;

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.Empty(mines);
	}

	[Fact]
	public void IsSameTeam_WithSameControlId_ReturnsTrue()
	{
		// Arrange
		Miner self = new();
		self.CreateRoleAllOption();
		self.Initialize();
		self.SetControlId(1);

		// Act
		bool sameTeam = self.IsSameTeam(self);

		// Assert
		Assert.True(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithDifferentControlId_ReturnsFalse()
	{
		// Arrange
		Miner self = new();
		self.CreateRoleAllOption();
		self.Initialize();
		self.SetControlId(1);
		Miner other = new();
		other.CreateRoleAllOption();
		other.Initialize();
		other.SetControlId(2);

		// Act
		bool sameTeam = self.IsSameTeam(other);

		// Assert
		Assert.False(sameTeam);
	}
}
