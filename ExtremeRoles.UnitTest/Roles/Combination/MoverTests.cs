using System;

using Hazel;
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
		this.context.AddCachedSprite(ObjectPath.MoverMove);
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

	[Fact]
	public void IsAbilityActive_ReflectsLocalPlayerMoveableState()
	{
		// Arrange
		Mover role = createInitializedMover();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(false);

		// Act
		bool inactive = role.IsAbilityActive();
		this.context.LocalPlayerMock.SetupGet(p => p.moveable).Returns(true);
		bool active = role.IsAbilityActive();

		// Assert
		Assert.False(inactive);
		Assert.True(active);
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
	public void RolePlayerKilledAction_AndAllReset_EnableUseButton()
	{
		// Arrange
		Mover role = createInitializedMover();
		MoverStatus status = Assert.IsType<MoverStatus>(role.Status);
		status.EnableUseButton = false;
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		bool afterKill = status.EnableUseButton;
		status.EnableUseButton = false;
		role.AllReset(this.context.LocalPlayerMock.Object);
		bool afterReset = status.EnableUseButton;

		// Assert
		Assert.True(afterKill);
		Assert.True(afterReset);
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
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Console>(0));
		this.context.SetShipStatus(ship.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void UseAbility_AndCleanUp_WhenMatchingConsoleExists_PicksUpAndPutsDownConsole()
	{
		// Arrange
		Mover role = createInitializedMover();
		Mock<Transform> parentTrans = new(IntPtr.Zero);
		Mock<GameObject> parentGo = new(IntPtr.Zero);
		parentTrans.SetupGet(t => t.gameObject).Returns(parentGo.Object);
		Mock<Transform> consoleTrans = new(IntPtr.Zero);
		consoleTrans.SetupProperty(t => t.position);
		consoleTrans.SetupGet(t => t.parent).Returns(parentTrans.Object);
		Mock<SpriteRenderer> consoleImg = new(IntPtr.Zero);
		consoleImg.SetupProperty(s => s.enabled, true);
		Mock<Collider2D> col = new(IntPtr.Zero);
		col.SetupProperty(c => c.enabled, true);
		col.SetupProperty(c => c.isTrigger, false);
		Mock<GameObject> consoleGo = new(IntPtr.Zero);
		consoleGo.Setup(g => g.GetComponents<Collider2D>()).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider2D>([col.Object]));
		Mock<Console> console = new(IntPtr.Zero);
		console.SetupGet(c => c.gameObject).Returns(consoleGo.Object);
		console.SetupGet(c => c.transform).Returns(consoleTrans.Object);
		console.SetupGet(c => c.Image).Returns(consoleImg.Object);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Console>([console.Object]));
		this.context.SetShipStatus(ship.Object);
		typeof(Mover)
			.GetField("targetConsole", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, console.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool pickedUp = role.UseAbility();
		bool disabledDuringCarry = !consoleImg.Object.enabled;
		bool useButtonDisabled = !Assert.IsType<MoverStatus>(role.Status).EnableUseButton;
		role.CleanUp();

		// Assert
		Assert.True(pickedUp);
		Assert.True(disabledDuringCarry);
		Assert.True(useButtonDisabled);
		Assert.True(consoleImg.Object.enabled);
		Assert.True(Assert.IsType<MoverStatus>(role.Status).EnableUseButton);
		Assert.Contains((byte)Mover.MoverRpc.Move, this.context.WrittenBytes);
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
		Mock<Transform> parentTrans = new(IntPtr.Zero);
		Mock<GameObject> parentGo = new(IntPtr.Zero);
		parentTrans.SetupGet(t => t.gameObject).Returns(parentGo.Object);
		Mock<Transform> consoleTrans = new(IntPtr.Zero);
		consoleTrans.SetupProperty(t => t.position);
		consoleTrans.SetupGet(t => t.parent).Returns(parentTrans.Object);
		Mock<SpriteRenderer> consoleImg = new(IntPtr.Zero);
		consoleImg.SetupProperty(s => s.enabled, true);
		Mock<GameObject> consoleGo = new(IntPtr.Zero);
		consoleGo.Setup(g => g.GetComponents<Collider2D>()).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider2D>(0));
		Mock<Console> console = new(IntPtr.Zero);
		console.SetupGet(c => c.gameObject).Returns(consoleGo.Object);
		console.SetupGet(c => c.transform).Returns(consoleTrans.Object);
		console.SetupGet(c => c.Image).Returns(consoleImg.Object);
		Mock<ShipStatus> ship = new(IntPtr.Zero);
		ship.SetupGet(s => s.AllConsoles).Returns(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Console>([console.Object]));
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

	[Fact]
	public void NoOpMeetingHooks_KeepStatusIntact()
	{
		// Arrange
		Mover role = createInitializedMover();

		// Act
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(Assert.IsType<MoverStatus>(role.Status).EnableUseButton);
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
