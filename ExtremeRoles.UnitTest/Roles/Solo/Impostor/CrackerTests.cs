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
		this.context.AddCachedSprite(ObjectPath.CrackerCrack);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Mock<MockPhysicsHelpersAnythingBetweenHelper> ab = new();
		ab.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>())).Returns(false);
		MockPhysicsHelpersAnythingBetweenHelper.Instance = ab.Object;
		setDeadBodies();
	}

	public void Dispose()
	{
		MockPhysicsHelpersAnythingBetweenHelper.Instance = this.previousAnythingBetweenHelper!;
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_RegisterResetObjectSystemAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Cracker);
		Cracker role = createInitializedCracker(removeBody: false);

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<ResetObjectSystem>(
			ExtremeSystemType.ResetObjectSystem, out _));
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_DisablesDeadBodyColliderWhenRemoveDisabled()
	{
		// Arrange
		Cracker role = createInitializedCracker(removeBody: false);
		ExtremeRoleManager.GameRole[1] = role;
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", new Vector3(0.3f, 0f, 0f), true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);

		Mock<BoxCollider2D> boxCol = new(IntPtr.Zero);
		boxCol.SetupProperty(c => c.enabled, true);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns((byte)2);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(0.3f, 0f));
		body.SetupGet(b => b.Reported).Returns(false);
		body.Setup(b => b.GetComponentInChildren<BoxCollider2D>()).Returns(boxCol.Object);

		// No dead body -> false
		setDeadBodies();
		bool noBodyCanUse = role.IsAbilityUse();

		// Valid body -> disables collider and sends RPC
		setDeadBodies(body.Object);
		this.context.ResetRpcBuffers();
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Missing role early return
		Cracker.CrackDeadBody(99, 2);

		// Assert
		Assert.False(noBodyCanUse);
		Assert.True(canUse);
		Assert.True(used);
		Assert.False(boxCol.Object.enabled);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	private static Cracker createInitializedCracker(bool removeBody)
	{
		Cracker role = new();
		role.CreateRoleAllOption();
		if (role.Loader.TryGet(Cracker.CrackerOption.RemoveDeadBody, out var opt) && opt is not null)
		{
			opt.Selection = removeBody ? 1 : 0;
		}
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
