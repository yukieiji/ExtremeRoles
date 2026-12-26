using System;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.GameEnd;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class WispTests : IDisposable
{
	private readonly RoleTestContext context;

	public WispTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(CombinationRoleType.Kids);
			this.context.AddCachedAssetBundle(
				string.Format(ObjectPath.AssetPlace, ObjectPath.Bomb.ToLower()),
				new Mock<Sprite>(IntPtr.Zero).Object);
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
	public void Initialize_LoadsConfiguredOptionsIntoRoleAndSystem()
	{
		// Arrange
		this.context.TranslationMock
			.Setup(t => t.GetString("WispFullDescription", It.IsAny<string>(), It.IsAny<Il2CppSystem.Object[]>()))
			.Returns("{0}:{1}");
		Kids manager = new();
		manager.CreateRoleAllOption();
		Wisp wisp = Assert.IsType<Wisp>(manager.CombGhostRole[ExtremeRoleId.Delinquent]);
		this.context.SetOptionSelection(wisp.Loader, Wisp.WispOption.WinNum, 7); // -5 + 7 = 2
		this.context.SetOptionSelection(wisp.Loader, Wisp.WispOption.TorchAbilityNum, 4); // 4
		this.context.SetOptionSelection(wisp.Loader, Wisp.WispOption.TorchNum, 2); // 1 + 2 = 3
		this.context.SetOptionSelection(wisp.Loader, Wisp.WispOption.TorchRange, 10); // 1.0 + 1.0 = 2.0
		this.context.SetOptionSelection(wisp.Loader, Wisp.WispOption.TorchActiveTime, 100); // 5.0 + 10.0 = 15.0
		this.context.SetOptionSelection(wisp.Loader, Wisp.WispOption.BlackOutTime, 25); // 2.5 + 2.5 = 5.0

		// Act
		wisp.Initialize();
		wisp.CreateAbility();
		wisp.SetAbilityNum(1);
		string desc = wisp.GetFullDescription();

		// Assert
		Assert.Equal(ExtremeGhostRoleId.Wisp, wisp.Id);
		Assert.Equal(ExtremeRoleType.Neutral, wisp.Team);
		Assert.Equal("2:0", desc);
		Assert.NotNull(wisp.Button);
		ICountBehavior behavior = Assert.IsType<ICountBehavior>(wisp.Button.Behavior, exactMatch: false);
		Assert.Equal(5, behavior.AbilityCount);
		bool hasSystem = ExtremeSystemTypeManager.Instance.TryGet<WispTorchSystem>(ExtremeSystemType.WispTorch, out WispTorchSystem? system);
		Assert.True(hasSystem);
		Assert.NotNull(system);
		Assert.Equal(3, getPrivateField<int>(system, "setNum"));
		Assert.Equal(2.0f, getPrivateField<float>(system, "range"), 3);
		Assert.Equal(15.0f, getPrivateField<float>(system, "activeTime"), 3);
		Assert.Equal(5.0f, getPrivateField<float>(system, "blackOutTime"), 3);
	}

	[Fact]
	public void IsWin_WhenSystemIsNotInitialized_ReturnsFalse()
	{
		// Arrange
		Wisp wisp = new();

		// Act
		bool isWin = wisp.IsWin(GameOverReason.CrewmatesByVote, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.False(isWin);
	}

	[Fact]
	public void IsWin_WhenEffectPlayerMeetsWinThreshold_ReturnsTrue()
	{
		// Arrange
		Wisp wisp = createInitializedWisp();
		wisp.SetGameControlId(7);
		var (_, alive1) = RoleTestContext.CreatePlayerMock(2, "Alive1", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, alive1.Object);
		wisp.SetWinPlayerNum(1);
		ExtremeSystemTypeManager.Instance.TryGet<WispTorchSystem>(ExtremeSystemType.WispTorch, out WispTorchSystem? system);
		int controlId = ExtremeGameModeManager.Instance.ShipOption.IsSameNeutralSameWin
			? PlayerStatistics.SameNeutralGameControlId
			: wisp.GameControlId;
		Mock<MessageReader> reader = new(IntPtr.Zero);
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(0) // removeNum
			.Returns(1) // curStateNum
			.Returns(controlId)
			.Returns(1); // playerNum == winNum (1)
		system!.Deserialize(reader.Object, false);

		// Act
		bool isWin = wisp.IsWin(GameOverReason.CrewmatesByVote, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.True(isWin);
	}

	[Fact]
	public void IsWin_WhenEffectPlayerBelowWinThreshold_ReturnsFalse()
	{
		// Arrange
		Wisp wisp = createInitializedWisp();
		wisp.SetGameControlId(7);
		var (_, alive1) = RoleTestContext.CreatePlayerMock(2, "Alive1", Vector3.zero, false, false);
		var (_, alive2) = RoleTestContext.CreatePlayerMock(3, "Alive2", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, alive1.Object, alive2.Object);
		wisp.SetWinPlayerNum(1);
		ExtremeSystemTypeManager.Instance.TryGet<WispTorchSystem>(ExtremeSystemType.WispTorch, out WispTorchSystem? system);
		int controlId = ExtremeGameModeManager.Instance.ShipOption.IsSameNeutralSameWin
			? PlayerStatistics.SameNeutralGameControlId
			: wisp.GameControlId;
		Mock<MessageReader> reader = new(IntPtr.Zero);
		reader.SetupSequence(r => r.ReadPackedInt32())
			.Returns(0)
			.Returns(1)
			.Returns(controlId)
			.Returns(1); // playerNum (1) < winNum (2)
		system!.Deserialize(reader.Object, false);

		// Act
		bool isWin = wisp.IsWin(GameOverReason.CrewmatesByVote, this.context.LocalPlayerInfoMock.Object);

		// Assert
		Assert.False(isWin);
	}

	[Fact]
	public void CreateAbility_AndSetAbilityNum_UpdatesAbilityCount()
	{
		// Arrange
		Wisp wisp = createInitializedWisp();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		wisp.CreateAbility();

		// Act
		wisp.SetAbilityNum(2);

		// Assert
		Assert.NotNull(wisp.Button);
		ICountBehavior behavior = Assert.IsType<ICountBehavior>(wisp.Button.Behavior, exactMatch: false);
		Assert.Equal(3, behavior.AbilityCount);
	}

	[Fact]
	public void UseAbility_SendsSetTorchSystemUpdate()
	{
		// Arrange
		Wisp wisp = createInitializedWisp();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		wisp.CreateAbility();
		this.context.ResetRpcBuffers();
		MethodInfo useMethod = typeof(Wisp).GetMethod("UseAbility", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		useMethod.Invoke(wisp, [null]);

		// Assert
		Assert.Equal(3, this.context.LastSentSystemBytes.Count);
		Assert.Equal((byte)ExtremeRoles.Module.SystemType.ExtremeSystemType.WispTorch, this.context.LastSentSystemBytes[0]);
		Assert.Equal((byte)WispTorchSystem.Ops.SetTorch, this.context.LastSentSystemBytes[1]);
		Assert.Equal((byte)1, this.context.LastSentSystemBytes[2]);
	}

	private static Wisp createInitializedWisp()
	{
		Kids manager = new();
		manager.CreateRoleAllOption();
		Wisp wisp = Assert.IsType<Wisp>(manager.CombGhostRole[ExtremeRoleId.Delinquent]);
		wisp.Initialize();
		return wisp;
	}

	private static T getPrivateField<T>(object instance, string fieldName)
	{
		return (T)instance.GetType()
			.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance)!
			.GetValue(instance)!;
	}
}
