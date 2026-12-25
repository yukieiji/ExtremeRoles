using System;

using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MoverTests : IDisposable
{
	private readonly RoleTestContext context;

	public MoverTests()
	{
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.MoverMove);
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
	public void MoverManager_CreateOption_RegistersMoverRole()
	{
		// Arrange
		MoverManager manager = new();

		// Act
		manager.CreateRoleAllOption();

		// Assert
		Assert.NotNull(manager.Loader);
		Assert.Equal(ExtremeRoleId.Mover, manager.BaseRole.Core.Id);
	}

	[Fact]
	public void RoleSpecificInit_InitializesMoverStatusWithUseAndVentEnabled()
	{
		// Arrange
		Mover role = createInitializedMover();

		// Act
		MoverStatus? status = role.Status as MoverStatus;

		// Assert
		Assert.NotNull(status);
		Assert.True(status.EnableUseButton);
		Assert.True(status.EnableVentButton);
	}

	[Fact]
	public void CreateAbility_CreatesReclickableCountButton()
	{
		// Arrange
		Mover role = createInitializedMover();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		ReclickCountBehavior behavior = Assert.IsType<ReclickCountBehavior>(role.Button.Behavior);
		Assert.Equal(3, behavior.AbilityCount);
	}

	[Theory]
	[InlineData(false, false)]
	[InlineData(true, true)]
	public void IsAbilityActive_ReflectsLocalPlayerMoveableState(bool moveable, bool expected)
	{
		// Arrange
		Mover role = createInitializedMover();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(moveable);

		// Act
		bool result = role.IsAbilityActive();

		// Assert
		Assert.Equal(expected, result);
	}

	[Fact]
	public void IsAbilityUse_WhenNoClosestConsole_ReturnsFalse()
	{
		// Arrange
		Mover role = createInitializedMover();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void CleanUp_EnablesUseButtonAndSendsResetRpc()
	{
		// Arrange
		Mover role = createInitializedMover();
		MoverStatus status = Assert.IsType<MoverStatus>(role.Status);
		status.EnableUseButton = false;
		this.context.LocalPlayerTransformMock.SetupGet(t => t.position).Returns(new Vector3(2.0f, 3.0f, 0.0f));
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(status.EnableUseButton);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Contains((byte)Mover.MoverRpc.Reset, this.context.WrittenBytes);
		Assert.Contains(2.0f, this.context.WrittenFloats);
		Assert.Contains(3.0f, this.context.WrittenFloats);
	}

	[Fact]
	public void RolePlayerKilledAction_EnablesUseButton()
	{
		// Arrange
		Mover role = createInitializedMover();
		MoverStatus status = Assert.IsType<MoverStatus>(role.Status);
		status.EnableUseButton = false;
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		Assert.True(status.EnableUseButton);
	}

	[Fact]
	public void AllReset_EnablesUseButton()
	{
		// Arrange
		Mover role = createInitializedMover();
		MoverStatus status = Assert.IsType<MoverStatus>(role.Status);
		status.EnableUseButton = false;

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(status.EnableUseButton);
	}

	[Fact]
	public void Ability_WhenResetRpcSentForRegisteredMover_EnablesUseButton()
	{
		// Arrange
		Mover role = createInitializedMover();
		MoverStatus status = Assert.IsType<MoverStatus>(role.Status);
		status.EnableUseButton = false;
		Mock<CustomNetworkTransform> netTransform = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(netTransform.Object);
		ExtremeRoleManager.GameRole[this.context.LocalPlayerMock.Object.PlayerId] = role;
		MessageReader reader = createReader(Mover.MoverRpc.Reset, this.context.LocalPlayerMock.Object.PlayerId, 4.0f, 5.0f);

		// Act
		Mover.Ability(ref reader);

		// Assert
		Assert.True(status.EnableUseButton);
		netTransform.Verify(t => t.SnapTo(It.IsAny<Vector2>()), Times.Once);
	}

	[Fact]
	public void UseAbility_WhenNoMatchingConsoleInShip_ReturnsFalseWithoutSendingRpc()
	{
		// Arrange
		Mover role = createInitializedMover();
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppReferenceArray<Console>(0));
		this.context.SetShipStatus(ship.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void UseAbility_WhenClosestValidConsoleExists_PicksUpConsoleAndSendsMoveRpc()
	{
		// Arrange
		Mover role = createInitializedMover();
		var (console, consoleImg) = setupConsoleMock(out Mock<Collider2D> col);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppReferenceArray<Console>([console.Object]));
		this.context.SetShipStatus(ship.Object);
		setupOverlapConsole(col.Object);
		role.IsAbilityUse();
		this.context.ResetRpcBuffers();

		// Act
		bool pickedUp = role.UseAbility();

		// Assert
		Assert.True(pickedUp);
		Assert.False(consoleImg.Object.enabled);
		Assert.False(Assert.IsType<MoverStatus>(role.Status).EnableUseButton);
		Assert.Contains((byte)Mover.MoverRpc.Move, this.context.WrittenBytes);
	}

	[Fact]
	public void CleanUp_WhenCarryingConsole_PutsDownConsoleAndSendsResetRpc()
	{
		// Arrange
		Mover role = createInitializedMover();
		var (console, consoleImg) = setupConsoleMock(out Mock<Collider2D> col);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppReferenceArray<Console>([console.Object]));
		this.context.SetShipStatus(ship.Object);
		setupOverlapConsole(col.Object);
		role.IsAbilityUse();
		role.UseAbility();
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(consoleImg.Object.enabled);
		Assert.True(Assert.IsType<MoverStatus>(role.Status).EnableUseButton);
		Assert.Contains((byte)Mover.MoverRpc.Reset, this.context.WrittenBytes);
	}

	[Fact]
	public void Ability_WhenMoveRpcSentForRegisteredMover_PicksUpConsole()
	{
		// Arrange
		Mover role = createInitializedMover();
		Mock<CustomNetworkTransform> netTransform = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(netTransform.Object);
		ExtremeRoleManager.GameRole[1] = role;
		var (console, consoleImg) = setupConsoleMock(out _);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppReferenceArray<Console>([console.Object]));
		this.context.SetShipStatus(ship.Object);

		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)Mover.MoverRpc.Move)
			.Returns((byte)1);
		readerMock.SetupSequence(r => r.ReadSingle())
			.Returns(1.0f)
			.Returns(2.0f);
		readerMock.Setup(r => r.ReadPackedInt32()).Returns(0);
		MessageReader reader = readerMock.Object;

		// Act
		Mover.Ability(ref reader);

		// Assert
		Assert.False(Assert.IsType<MoverStatus>(role.Status).EnableUseButton);
		Assert.False(consoleImg.Object.enabled);
	}

	[Fact]
	public void Ability_WhenRoleMissingOrUnknown_DoesNothing()
	{
		// Arrange
		MessageReader reader = createReader(Mover.MoverRpc.Reset, 99, 1.0f, 2.0f);

		// Act
		Mover.Ability(ref reader);

		// Assert
		Assert.Empty(ExtremeRoleManager.GameRole);
	}

	private void setupOverlapConsole(Collider2D collider)
	{
		this.context.LocalPlayerMock.SetupGet(p => p.MaxReportDistance).Returns(5.0f);
		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap
			.Setup(x => x.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>([collider]));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;
	}

	private static (Mock<Console> console, Mock<SpriteRenderer> image) setupConsoleMock(out Mock<Collider2D> col)
	{
		Mock<Transform> parentTrans = new(IntPtr.Zero);
		Mock<GameObject> parentGo = new(IntPtr.Zero);
		parentTrans.SetupGet(t => t.gameObject).Returns(parentGo.Object);
		Mock<Transform> consoleTrans = new(IntPtr.Zero);
		consoleTrans.SetupProperty(t => t.position, Vector3.zero);
		consoleTrans.SetupGet(t => t.parent).Returns(parentTrans.Object);
		Mock<SpriteRenderer> consoleImg = new(IntPtr.Zero);
		consoleImg.SetupProperty(s => s.enabled, true);
		col = new Mock<Collider2D>(IntPtr.Zero);
		col.SetupProperty(c => c.enabled, true);
		col.SetupProperty(c => c.isTrigger, false);
		col.SetupGet(c => c.transform).Returns(consoleTrans.Object);
		Mock<GameObject> consoleGo = new(IntPtr.Zero);
		consoleGo.Setup(g => g.GetComponents<Collider2D>()).Returns(new Il2CppReferenceArray<Collider2D>([col.Object]));
		Mock<Console> console = new(IntPtr.Zero);
		console.SetupGet(c => c.gameObject).Returns(consoleGo.Object);
		console.SetupGet(c => c.transform).Returns(consoleTrans.Object);
		console.SetupGet(c => c.Image).Returns(consoleImg.Object);
		console.SetupGet(c => c.UsableDistance).Returns(5.0f);
		console.SetupGet(c => c.checkWalls).Returns(false);
		console.SetupGet(c => c.onlySameRoom).Returns(false);
		console.SetupGet(c => c.onlyFromBelow).Returns(false);
		Console consoleObj = console.Object;
		col.Setup(c => c.TryGetComponent<Console>(out It.Ref<Console>.IsAny))
			.Returns((out Console found) =>
			{
				found = consoleObj;
				return true;
			});
		return (console, consoleImg);
	}

	private static Mover createInitializedMover()
	{
		MoverManager manager = new();
		manager.CreateRoleAllOption();
		Mover role = Assert.IsType<Mover>(manager.BaseRole);
		role.Initialize();
		return role;
	}

	private static MessageReader createReader(Mover.MoverRpc rpc, byte playerId, float x, float y)
	{
		Mock<MessageReader> readerMock = new(IntPtr.Zero);
		readerMock.SetupSequence(r => r.ReadByte())
			.Returns((byte)rpc)
			.Returns(playerId);
		readerMock.SetupSequence(r => r.ReadSingle())
			.Returns(x)
			.Returns(y);
		return readerMock.Object;
	}
}
