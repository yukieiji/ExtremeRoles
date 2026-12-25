using System;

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

	public PainterTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousGetKeyHelper = MockInputGetKeyHelper.Instance;
		this.previousAnythingBetweenHelper = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.PainterPaintRandom);
		this.context.AddCachedSprite(ObjectPath.PainterPaintTrans);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Mock<MockPhysicsHelpersAnythingBetweenHelper> ab = new();
		ab.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>())).Returns(false);
		MockPhysicsHelpersAnythingBetweenHelper.Instance = ab.Object;
		setDeadBodies();
		setShiftHeld(false);
	}

	public void Dispose()
	{
		MockPhysicsHelpersAnythingBetweenHelper.Instance = this.previousAnythingBetweenHelper!;
		MockInputGetKeyHelper.Instance = this.previousGetKeyHelper!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Painter);
		Painter role = createInitializedPainter();

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_PaintTransparentAndRandomColors()
	{
		// Arrange
		Painter role = createInitializedPainter();
		role.CreateAbility();
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", new Vector3(0.3f, 0f, 0f), true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);

		Mock<Material> mat = new(IntPtr.Zero);
		Mock<SpriteRenderer> rend = new(IntPtr.Zero);
		rend.SetupProperty(r => r.color, new Color(1f, 0.5f, 0.25f, 1.0f));
		rend.SetupGet(r => r.material).Returns(mat.Object);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns((byte)2);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(0.3f, 0f));
		body.SetupGet(b => b.Reported).Returns(false);
		body.SetupGet(b => b.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>([rend.Object]));

		// No dead body -> false
		setDeadBodies();
		bool noBodyUse = role.IsAbilityUse();

		// Dead body + transparent mode (no shift)
		setDeadBodies(body.Object);
		setShiftHeld(false);
		bool transCanUse = role.IsAbilityUse();
		this.context.ResetRpcBuffers();
		bool transUsed = role.UseAbility();
		float alphaAfterTrans = rend.Object.color.a;

		// Dead body + random color mode (shift held)
		setShiftHeld(true);
		bool randCanUse = role.IsAbilityUse();
		bool randUsed = role.UseAbility();

		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.False(noBodyUse);
		Assert.True(transCanUse);
		Assert.True(transUsed);
		Assert.Equal(0.0f, alphaAfterTrans, 3);
		Assert.True(randCanUse);
		Assert.True(randUsed);
		mat.Verify(m => m.SetColor("_BackColor", It.IsAny<Color>()), Times.Once);
		mat.Verify(m => m.SetColor("_BodyColor", It.IsAny<Color>()), Times.Once);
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
