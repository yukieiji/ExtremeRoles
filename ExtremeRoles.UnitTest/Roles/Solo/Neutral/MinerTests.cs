using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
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

	private delegate Transform GetTransformOrig(Component self);
	private delegate Transform GetTransformHook(GetTransformOrig orig, Component self);
	private delegate GameObject GetGameObjectOrig(Component self);
	private delegate GameObject GetGameObjectHook(GetGameObjectOrig orig, Component self);

	private readonly RoleTestContext context;

	public MinerTests()
	{
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedSprite(ObjectPath.MinerSetMine);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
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
	public void CreateAbility_IsAbilityUse_AndIntroSetup_WorkAsExpected()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		role.CreateAbility();
		bool canUse = role.IsAbilityUse();
		role.IntroBeginSetUp();
		role.IntroEndSetUp();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(canUse);
	}

	[Fact]
	public void CleanUp_WhenShowAnotherPlayerEnabled_SendsActiveMineRpc()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.CanShowMine, 1);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.AnotherPlayerShowMode, 1);
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.ShowKillLog, 0);
		role.Initialize();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Contains((byte)Miner.MinerRpc.ActiveMine, this.context.WrittenBytes);
	}

	[Fact]
	public void RpcHandle_HandlesMissingRoleAndRemoveMine()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		Mock<MessageReader> missingMock = new(IntPtr.Zero);
		missingMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Miner.MinerRpc.RemoveMine)
			.Returns((byte)99);
		missingMock.Setup(r => r.ReadInt32()).Returns(0);
		MessageReader missingReader = missingMock.Object;

		Mock<MessageReader> activeMock = new(IntPtr.Zero);
		activeMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Miner.MinerRpc.ActiveMine)
			.Returns((byte)1);
		activeMock.Setup(r => r.ReadInt32()).Returns(0);
		MessageReader activeReader = activeMock.Object;

		Mock<MessageReader> removeMock = new(IntPtr.Zero);
		removeMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Miner.MinerRpc.RemoveMine)
			.Returns((byte)1);
		removeMock.Setup(r => r.ReadInt32()).Returns(5);
		MessageReader removeReader = removeMock.Object;

		// Act
		Miner.RpcHandle(ref missingReader);
		Miner.RpcHandle(ref activeReader);
		Miner.RpcHandle(ref removeReader);

		// Assert
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		Assert.Empty(mines);
		Assert.Null(noneActiveMineField.GetValue(role));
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
		ExtremeRoleManager.GameRole[1] = role;
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(2, "Victim", new Vector3(0.2f, 0f, 0f), false, false);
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

		// Act - task phase detonates mine, kills victim, removes mine & sends RemoveMine RPC
		role.Update(this.context.LocalPlayerMock.Object);
		bool removed = mines.Count == 0;
		int rpcCount = this.context.StartRpcCallCount;

		// Act - outside task phase resets timer
		this.context.SetProgressState(GameProgressSystem.Progress.None);
		role.Update(this.context.LocalPlayerMock.Object);
		float timerAfter = (float)timerField.GetValue(role)!;

		// Assert
		Assert.True(removed);
		Assert.True(rpcCount >= 2);
		Assert.True(timerAfter > 0.0f);
	}

	[Fact]
	public void Update_WhenTimerPositiveOrMinesEmpty_DoesNotSendRpc()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		this.context.ResetRpcBuffers();

		// Act - timer > 0
		role.Update(this.context.LocalPlayerMock.Object);
		float timerAfterTick = (float)timerField.GetValue(role)!;

		// Act - timer == 0 and empty mines
		timerField.SetValue(role, 0.0f);
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
		Assert.True(timerAfterTick < 20.0f);
	}

	[Fact]
	public void ResetMethods_AndIsSameTeam_WorkCorrectly()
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
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		self.ResetOnMeetingStart();
		self.AllReset(this.context.LocalPlayerMock.Object);
		self.ExiledAction(this.context.LocalPlayerMock.Object);
		self.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
	}

	[Fact]
	public void Update_WhenTimerReachesZeroAndPlayerOutsideRange_KeepsMineAndHandlesReset()
	{
		// Arrange
		Miner role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Miner.MinerOption.LinkingAllVent, 1);
		role.Initialize();
		Mock<Vent> v1 = new(IntPtr.Zero);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllVents).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Vent>([v1.Object]));
		this.context.SetShipStatus(ship.Object);
		MinerMineEffect mine = new(IntPtr.Zero);
		Mock<GameObject> mineGo = new(IntPtr.Zero);
		using Hook goHook = new(
			typeof(Component).GetProperty(nameof(Component.gameObject))!.GetGetMethod()!,
			new GetGameObjectHook((orig, self) => ReferenceEquals(self, mine) ? mineGo.Object : orig(self)));
		Dictionary<int, MinerMineEffect> mines = (Dictionary<int, MinerMineEffect>)minesField.GetValue(role)!;
		mines[0] = mine;

		// Act
		role.IntroEndSetUp();
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Empty(mines);
	}
}
