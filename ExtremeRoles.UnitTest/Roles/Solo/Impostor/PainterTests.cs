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
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjects;

	public PainterTests()
	{
		this.previousFindObjects = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.PainterPaintRandom);
		this.context.AddCachedSprite(ObjectPath.PainterPaintTrans);
	}

	public void Dispose()
	{
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjects!;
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
	public void PaintDeadBody_WhenTransparentMode_SetsRendererAlphaToZero()
	{
		// Arrange
		var (_, targetInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(targetInfo.Object);

		Mock<SpriteRenderer> rendMock = new(IntPtr.Zero);
		rendMock.SetupProperty(r => r.color);
		rendMock.Object.color = new Color(1f, 0.5f, 0.25f, 1f);
		Mock<DeadBody> bodyMock = new(IntPtr.Zero);
		bodyMock.SetupGet(b => b.ParentId).Returns((byte)2);
		bodyMock.SetupGet(b => b.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>([rendMock.Object]));

		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>([bodyMock.Object]));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		Painter.PaintDeadBody(2, byte.MinValue);

		// Assert
		Assert.Equal(0f, rendMock.Object.color.a, 3);
	}

	[Fact]
	public void PaintDeadBody_WhenRandomColorMode_SetsBackAndBodyColorsOnMaterial()
	{
		// Arrange
		var (_, targetInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(targetInfo.Object);

		Mock<Material> matMock = new(IntPtr.Zero);
		matMock.Setup(m => m.SetColor(It.IsAny<string>(), It.IsAny<Color>()));
		Mock<SpriteRenderer> rendMock = new(IntPtr.Zero);
		rendMock.SetupProperty(r => r.color);
		rendMock.SetupGet(r => r.material).Returns(matMock.Object);
		Mock<DeadBody> bodyMock = new(IntPtr.Zero);
		bodyMock.SetupGet(b => b.ParentId).Returns((byte)2);
		bodyMock.SetupGet(b => b.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>([rendMock.Object]));

		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(x => x.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>([bodyMock.Object]));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;

		// Act
		Painter.PaintDeadBody(2, byte.MaxValue);

		// Assert
		matMock.Verify(m => m.SetColor("_BackColor", It.IsAny<Color>()), Times.Once);
		matMock.Verify(m => m.SetColor("_BodyColor", It.IsAny<Color>()), Times.Once);
	}
}
