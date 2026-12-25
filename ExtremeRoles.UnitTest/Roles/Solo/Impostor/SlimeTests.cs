using System;
using System.Collections.Generic;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Avalon;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class SlimeTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];

	public SlimeTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.SlimeMorph);
			Mock<CosmeticsLayer> cosmetics = new(IntPtr.Zero);
			cosmetics.SetupProperty(c => c.Visible);
			cosmetics.SetupProperty(c => c.lockVisible);
			this.context.LocalPlayerMock.SetupGet(p => p.cosmetics).Returns(cosmetics.Object);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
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
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Slime);
		Slime role = createInitializedSlime();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.Loader.GetValue<Slime.Option, bool>(Slime.Option.SeeMorphMerlin));
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityActive_WhenImmovableAndNotKilling_ReturnsFalse()
	{
		// Arrange
		Slime role = createInitializedSlime();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(false);

		// Act
		bool isActive = role.IsAbilityActive();

		// Assert
		Assert.False(isActive);
	}

	[Fact]
	public void IsAbilityActive_WhenOnStartKill_ReturnsTrueEvenIfImmovable()
	{
		// Arrange
		Slime role = createInitializedSlime();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(false);
		role.OnStartKill();

		// Act
		bool isActive = role.IsAbilityActive();

		// Assert
		Assert.True(isActive);
	}

	[Fact]
	public void IsAbilityActive_AfterOnEndKill_ReturnsFalseWhenImmovable()
	{
		// Arrange
		Slime role = createInitializedSlime();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(false);
		role.OnStartKill();
		role.OnEndKill();

		// Act
		bool isActive = role.IsAbilityActive();

		// Assert
		Assert.False(isActive);
	}

	[Fact]
	public void IsAbilityActive_WhenMoveable_ReturnsTrue()
	{
		// Arrange
		Slime role = createInitializedSlime();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(true);

		// Act
		bool isActive = role.IsAbilityActive();

		// Assert
		Assert.True(isActive);
	}

	[Fact]
	public void CleanUp_RestoresVisibilityAndSendsResetRpc()
	{
		// Arrange
		Slime role = createInitializedSlime();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Object.cosmetics.Visible = false;
		this.context.LocalPlayerMock.Object.cosmetics.lockVisible = true;
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(this.context.LocalPlayerMock.Object.cosmetics.Visible);
		Assert.False(this.context.LocalPlayerMock.Object.cosmetics.lockVisible);
		Assert.Equal([(byte)RPCOperator.Command.SlimeAbility], this.rpcCommands);
		Assert.Equal([(byte)Slime.SlimeRpc.Reset, (byte)1], this.rpcBytes);
	}

	[Fact]
	public void AbilityRpc_Reset_RestoresVisibilityAndClearsKillingFlag()
	{
		// Arrange
		Slime role = createInitializedSlime();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(false);
		role.OnStartKill();
		this.context.LocalPlayerMock.Object.cosmetics.Visible = false;
		this.context.LocalPlayerMock.Object.cosmetics.lockVisible = true;
		Mock<MessageReader> resetReaderMock = new(IntPtr.Zero);
		resetReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Slime.SlimeRpc.Reset)
			.Returns((byte)1);
		MessageReader resetReader = resetReaderMock.Object;

		// Act
		Slime.Ability(ref resetReader);

		// Assert
		Assert.True(this.context.LocalPlayerMock.Object.cosmetics.Visible);
		Assert.False(this.context.LocalPlayerMock.Object.cosmetics.lockVisible);
		Assert.False(role.IsAbilityActive());
	}

	[Fact]
	public void AbilityRpc_Reset_WhenSeeMorphMerlinTrueAndLocalIsMarlin_DoesNotReset()
	{
		// Arrange
		Slime role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Slime.Option.SeeMorphMerlin, 1);
		role.Initialize();
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new Marlin();
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)2);
		this.context.LocalPlayerMock.Object.cosmetics.Visible = false;
		this.context.LocalPlayerMock.Object.cosmetics.lockVisible = true;
		Mock<MessageReader> marlinMock = new(IntPtr.Zero);
		marlinMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Slime.SlimeRpc.Reset)
			.Returns((byte)1);
		MessageReader marlinReader = marlinMock.Object;

		// Act
		Slime.Ability(ref marlinReader);

		// Assert
		Assert.False(this.context.LocalPlayerMock.Object.cosmetics.Visible);
		Assert.True(this.context.LocalPlayerMock.Object.cosmetics.lockVisible);
	}

	[Fact]
	public void AbilityRpc_Reset_WhenSeeMorphMerlinFalseAndLocalIsMarlin_ResetsVisibility()
	{
		// Arrange
		Slime role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Slime.Option.SeeMorphMerlin, 0);
		role.Initialize();
		var (slimePlayer, slimeInfo) = RoleTestContext.CreatePlayerMock(1, "Slime", Vector3.zero, false, false);
		Mock<CosmeticsLayer> slimeCosmetics = new(IntPtr.Zero);
		slimeCosmetics.SetupProperty(c => c.Visible, false);
		slimeCosmetics.SetupProperty(c => c.lockVisible, true);
		slimePlayer.SetupGet(p => p.cosmetics).Returns(slimeCosmetics.Object);
		var (marlinPlayer, marlinInfo) = RoleTestContext.CreatePlayerMock(2, "Marlin", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new Marlin();
		this.context.LocalPlayerMock.SetupGet(p => p.PlayerId).Returns((byte)2);
		this.context.SetupGameData(slimeInfo.Object, marlinInfo.Object);
		this.context.SetAllPlayerControls(slimePlayer.Object, marlinPlayer.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(slimePlayer.Object);
		Mock<MessageReader> marlinMock = new(IntPtr.Zero);
		marlinMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Slime.SlimeRpc.Reset)
			.Returns((byte)1);
		MessageReader marlinReader = marlinMock.Object;

		// Act
		Slime.Ability(ref marlinReader);

		// Assert
		Assert.True(slimePlayer.Object.cosmetics.Visible);
		Assert.False(slimePlayer.Object.cosmetics.lockVisible);
	}

	[Fact]
	public void AbilityRpc_MorphWithNullConsoleImage_LeavesVisibilityUnchanged()
	{
		// Arrange
		Slime role = createInitializedSlime();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Object.cosmetics.Visible = true;
		this.context.LocalPlayerMock.Object.cosmetics.lockVisible = false;
		Mock<ShipStatus> shipForMorph = new(IntPtr.Zero);
		Mock<Console> emptyConsole = new(IntPtr.Zero);
		shipForMorph.SetupGet(s => s.AllConsoles).Returns(new Il2CppReferenceArray<Console>([emptyConsole.Object]));
		this.context.SetShipStatus(shipForMorph.Object);
		Mock<MessageReader> morphReaderMock = new(IntPtr.Zero);
		morphReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Slime.SlimeRpc.Morph)
			.Returns((byte)1);
		morphReaderMock.Setup(r => r.ReadPackedInt32()).Returns(0);
		MessageReader morphReader = morphReaderMock.Object;

		// Act
		Slime.Ability(ref morphReader);

		// Assert
		Assert.True(this.context.LocalPlayerMock.Object.cosmetics.Visible);
		Assert.False(this.context.LocalPlayerMock.Object.cosmetics.lockVisible);
	}

	[Fact]
	public void AbilityRpc_UnknownOp_LeavesVisibilityUnchanged()
	{
		// Arrange
		Slime role = createInitializedSlime();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Object.cosmetics.Visible = false;
		this.context.LocalPlayerMock.Object.cosmetics.lockVisible = true;
		Mock<MessageReader> unknownReaderMock = new(IntPtr.Zero);
		unknownReaderMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)99)
			.Returns((byte)1);
		MessageReader unknownReader = unknownReaderMock.Object;

		// Act
		Slime.Ability(ref unknownReader);

		// Assert
		Assert.False(this.context.LocalPlayerMock.Object.cosmetics.Visible);
		Assert.True(this.context.LocalPlayerMock.Object.cosmetics.lockVisible);
	}

	[Fact]
	public void IsAbilityUse_WhenNoConsoleNearby_ReturnsFalse()
	{
		// Arrange
		Slime role = createInitializedSlime();
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppReferenceArray<Console>(0));
		this.context.SetShipStatus(ship.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenValidConsoleNearby_ReturnsTrue()
	{
		// Arrange
		Slime role = createInitializedSlime();
		Mock<Transform> consoleTf = new(IntPtr.Zero);
		consoleTf.SetupGet(t => t.position).Returns(new Vector3(0.5f, 0f, 0f));
		Mock<SpriteRenderer> imgMock = new(IntPtr.Zero);
		Mock<Console> consoleMock = new(IntPtr.Zero);
		consoleMock.SetupGet(c => c.Image).Returns(imgMock.Object);
		consoleMock.SetupGet(c => c.transform).Returns(consoleTf.Object);
		consoleMock.SetupGet(c => c.UsableDistance).Returns(1.5f);
		consoleMock.SetupGet(c => c.onlySameRoom).Returns(false);
		consoleMock.SetupGet(c => c.onlyFromBelow).Returns(false);
		consoleMock.SetupGet(c => c.checkWalls).Returns(false);

		Mock<Collider2D> colliderMock = new(IntPtr.Zero);
		colliderMock.SetupGet(c => c.transform).Returns(consoleTf.Object);
		colliderMock
			.Setup(c => c.TryGetComponent<Console>(out It.Ref<Console>.IsAny))
			.Returns((out Console comp) =>
			{
				comp = consoleMock.Object;
				return true;
			});

		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap
			.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>([colliderMock.Object]));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;

		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppReferenceArray<Console>([consoleMock.Object]));
		this.context.SetShipStatus(ship.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenNoTargetConsole_ReturnsFalse()
	{
		// Arrange
		Slime role = createInitializedSlime();
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppReferenceArray<Console>(0));
		this.context.SetShipStatus(ship.Object);

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.False(used);
	}

	[Fact]
	public void RolePlayerKilledAction_RestoresVisibility()
	{
		// Arrange
		Slime role = createInitializedSlime();
		this.context.LocalPlayerMock.Object.cosmetics.Visible = false;
		this.context.LocalPlayerMock.Object.cosmetics.lockVisible = true;
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.True(this.context.LocalPlayerMock.Object.cosmetics.Visible);
		Assert.False(this.context.LocalPlayerMock.Object.cosmetics.lockVisible);
	}

	[Fact]
	public void AllReset_RestoresVisibility()
	{
		// Arrange
		Slime role = createInitializedSlime();
		this.context.LocalPlayerMock.Object.cosmetics.Visible = false;
		this.context.LocalPlayerMock.Object.cosmetics.lockVisible = true;

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(this.context.LocalPlayerMock.Object.cosmetics.Visible);
		Assert.False(this.context.LocalPlayerMock.Object.cosmetics.lockVisible);
	}

	private static Slime createInitializedSlime()
	{
		Slime role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
