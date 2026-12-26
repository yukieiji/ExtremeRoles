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
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class PainterTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;
	private readonly MockInputGetKeyHelper? previousGetKeyHelper;
	private readonly MockPhysicsHelpersAnythingBetweenHelper? previousAnythingBetweenHelper;
	private readonly List<byte> rpcCommands = [];
	private readonly List<byte> rpcBytes = [];

	public PainterTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousGetKeyHelper = MockInputGetKeyHelper.Instance;
		this.previousAnythingBetweenHelper = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.PainterPaintRandom);
			this.context.AddCachedSprite(ObjectPath.PainterPaintTrans);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			Mock<MessageWriter> rpcWriter = new(IntPtr.Zero);
			rpcWriter.Setup(w => w.Write(It.IsAny<byte>())).Callback((byte b) => this.rpcBytes.Add(b));
			this.context.ClientMock
				.Setup(c => c.StartRpcImmediately(It.IsAny<uint>(), It.IsAny<byte>(), It.IsAny<SendOption>(), It.IsAny<int>()))
				.Callback((uint _, byte cmd, SendOption _, int _) => this.rpcCommands.Add(cmd))
				.Returns(rpcWriter.Object);
			Mock<MockPhysicsHelpersAnythingBetweenHelper> ab = new();
			ab.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>())).Returns(false);
			MockPhysicsHelpersAnythingBetweenHelper.Instance = ab.Object;
			setDeadBodies();
			setShiftHeld(false);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockPhysicsHelpersAnythingBetweenHelper.Instance = this.previousAnythingBetweenHelper!;
		MockInputGetKeyHelper.Instance = this.previousGetKeyHelper!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Painter);
		Painter role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1.0f, role.Loader.GetValue<Painter.PainterOption, float>(Painter.PainterOption.CanPaintDistance), 2);
	}

	[Fact]
	public void CreateAbility_InitializesButton()
	{
		// Arrange
		Painter role = createInitializedPainter();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenNoDeadBody_ReturnsFalse()
	{
		// Arrange
		Painter role = createInitializedPainter();
		role.CreateAbility();
		setDeadBodies();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.False(canUse);
	}

	[Fact]
	public void IsAbilityUse_WhenDeadBodyInRange_ReturnsTrue()
	{
		// Arrange
		Painter role = createInitializedPainter();
		role.CreateAbility();
		var (_, _, body) = setupDeadBody(2, new Vector3(0.3f, 0f, 0f));
		setDeadBodies(body.Object);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenShiftNotHeld_SendsTransparentRpcAndSetsAlphaZero()
	{
		// Arrange
		Painter role = createInitializedPainter();
		role.CreateAbility();
		var (rend, _, body) = setupDeadBody(2, new Vector3(0.3f, 0f, 0f));
		setDeadBodies(body.Object);
		setShiftHeld(false);
		role.IsAbilityUse();
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal(0.0f, rend.Object.color.a, 3);
		Assert.Equal([(byte)RPCOperator.Command.PainterPaintBody], this.rpcCommands);
		Assert.Equal([(byte)2, byte.MinValue], this.rpcBytes);
	}

	[Fact]
	public void UseAbility_WhenShiftHeld_SendsRandomColorRpcAndSetsMaterialColors()
	{
		// Arrange
		Painter role = createInitializedPainter();
		role.CreateAbility();
		var (_, mat, body) = setupDeadBody(2, new Vector3(0.3f, 0f, 0f));
		setDeadBodies(body.Object);
		setShiftHeld(true);
		role.IsAbilityUse();
		this.rpcCommands.Clear();
		this.rpcBytes.Clear();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal([(byte)RPCOperator.Command.PainterPaintBody], this.rpcCommands);
		Assert.Equal([(byte)2, byte.MaxValue], this.rpcBytes);
		mat.Verify(m => m.SetColor("_BackColor", It.IsAny<Color>()), Times.Once);
		mat.Verify(m => m.SetColor("_BodyColor", It.IsAny<Color>()), Times.Once);
	}

	private (Mock<SpriteRenderer> rend, Mock<Material> mat, Mock<DeadBody> body) setupDeadBody(byte playerId, Vector3 pos)
	{
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(playerId, "Dead", pos, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);

		Mock<Material> mat = new(IntPtr.Zero);
		Mock<SpriteRenderer> rend = new(IntPtr.Zero);
		rend.SetupProperty(r => r.color, new Color(1f, 0.5f, 0.25f, 1.0f));
		rend.SetupGet(r => r.material).Returns(mat.Object);

		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns(playerId);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(pos.x, pos.y));
		body.SetupGet(b => b.Reported).Returns(false);
		body.SetupGet(b => b.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>([rend.Object]));

		return (rend, mat, body);
	}

	private static Painter createInitializedPainter()
	{
		Painter role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}

	private static void setDeadBodies(params DeadBody[] bodies)
	{
		Mock<MockObjectFindObjectsOfTypeHelper3> helper = new();
		helper.Setup(h => h.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(bodies));
		MockObjectFindObjectsOfTypeHelper3.Instance = helper.Object;

		Collider2D[] colliders = new Collider2D[bodies.Length];
		for (int i = 0; i < bodies.Length; i++)
		{
			DeadBody body = bodies[i];
			Mock<Collider2D> col = new(IntPtr.Zero);
			col.Setup(c => c.CompareTag("DeadBody")).Returns(true);
			col.Setup(c => c.GetComponent<DeadBody>()).Returns(body);
			colliders[i] = col.Object;
		}
		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>(colliders));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;
	}

	private static void setShiftHeld(bool held)
	{
		Mock<MockInputGetKeyHelper> helper = new();
		helper.Setup(h => h.Invoke(It.IsAny<KeyCode>()))
			.Returns((KeyCode code) => held && (code == KeyCode.LeftShift || code == KeyCode.RightShift));
		MockInputGetKeyHelper.Instance = helper.Object;
	}
}
