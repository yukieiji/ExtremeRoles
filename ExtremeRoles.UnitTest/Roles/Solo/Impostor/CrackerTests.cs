using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CrackerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;
	private readonly MockPhysicsHelpersAnythingBetweenHelper? previousAnythingBetweenHelper;

	public CrackerTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousAnythingBetweenHelper = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.CrackerCrack);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			Mock<MockPhysicsHelpersAnythingBetweenHelper> ab = new();
			ab.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>())).Returns(false);
			MockPhysicsHelpersAnythingBetweenHelper.Instance = ab.Object;
			setDeadBodies();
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
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_RegisterResetObjectSystem()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Cracker);
		Cracker role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.False(role.IsRemoveDeadBody);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<ResetObjectSystem>(
			ExtremeSystemType.ResetObjectSystem, out _));
	}

	[Fact]
	public void Initialize_WhenRemoveDeadBodyOptionEnabled_SetsIsRemoveDeadBodyTrue()
	{
		// Arrange
		Cracker role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Cracker.CrackerOption.RemoveDeadBody, 1);

		// Act
		role.Initialize();

		// Assert
		Assert.True(role.IsRemoveDeadBody);
	}

	[Fact]
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		Cracker role = createInitializedCracker(removeBody: false);

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenNoDeadBody_ReturnsFalse()
	{
		// Arrange
		Cracker role = createInitializedCracker(removeBody: false);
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
		Cracker role = createInitializedCracker(removeBody: false);
		var (_, _) = setupDeadBody(2, new Vector3(0.3f, 0f, 0f));

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenRemoveDisabled_DisablesColliderAndSendsExpectedRpc()
	{
		// Arrange
		Cracker role = createInitializedCracker(removeBody: false);
		ExtremeRoleManager.GameRole[1] = role;
		var (_, boxCol) = setupDeadBody(2, new Vector3(0.3f, 0f, 0f));
		role.IsAbilityUse();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)1, (byte)2];
		Assert.True(used);
		Assert.False(boxCol.Object.enabled);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
	}

	[Fact]
	public void CrackDeadBody_WhenRoleMissing_LeavesColliderEnabled()
	{
		// Arrange
		var (_, boxCol) = setupDeadBody(2, new Vector3(0.3f, 0f, 0f));

		// Act
		Cracker.CrackDeadBody(99, 2);

		// Assert
		Assert.True(boxCol.Object.enabled);
	}

	[Fact]
	public void CrackDeadBody_WhenRemoveEnabledAndTargetDoesNotMatch_LeavesOtherColliderEnabled()
	{
		// Arrange
		Cracker role = createInitializedCracker(removeBody: true);
		ExtremeRoleManager.GameRole[1] = role;
		var (_, otherBoxCol) = setupDeadBody(2, new Vector3(0.3f, 0f, 0f));

		// Act
		Cracker.CrackDeadBody(1, 3);

		// Assert
		Assert.True(otherBoxCol.Object.enabled);
	}

	private (Mock<DeadBody> body, Mock<BoxCollider2D> boxCol) setupDeadBody(byte deadPlayerId, Vector3 pos)
	{
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(deadPlayerId, "Dead", pos, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);

		Mock<BoxCollider2D> boxCol = new(IntPtr.Zero);
		boxCol.SetupProperty(c => c.enabled, true);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns(deadPlayerId);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(pos.x, pos.y));
		body.SetupGet(b => b.Reported).Returns(false);
		body.Setup(b => b.GetComponentInChildren<BoxCollider2D>()).Returns(boxCol.Object);
		setDeadBodies(body.Object);
		return (body, boxCol);
	}

	private Cracker createInitializedCracker(bool removeBody)
	{
		Cracker role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Cracker.CrackerOption.RemoveDeadBody, removeBody ? 1 : 0);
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
}
