using System;
using System.Collections;
using System.Reflection;

using BepInEx.Unity.IL2CPP.Utils;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CarrierTests : IDisposable
{
	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;
	private readonly MockPhysicsHelpersAnythingBetweenHelper? previousAnythingBetweenHelper;

	public CarrierTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousAnythingBetweenHelper = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.CarrierCarry);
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
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Carrier);
		Carrier role = createInitializedCarrier(canReport: true);

		// Act
		role.CreateAbility();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void CarryAndAllReset_ToggleRendererAlphaAndCollider()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: false);
		ExtremeRoleManager.GameRole[1] = role;
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", new Vector3(0.2f, 0f, 0f), true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);

		Mock<SpriteRenderer> rend = new(IntPtr.Zero);
		rend.SetupProperty(r => r.color, new Color(1f, 0f, 0f, 0.8f));
		Mock<BoxCollider2D> collider = new(IntPtr.Zero);
		collider.SetupProperty(c => c.enabled, true);
		Mock<Transform> bodyTrans = new(IntPtr.Zero);
		bodyTrans.SetupProperty(t => t.position);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns((byte)2);
		body.SetupGet(b => b.transform).Returns(bodyTrans.Object);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(0.2f, 0f));
		body.SetupGet(b => b.Reported).Returns(false);
		body.SetupGet(b => b.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>([rend.Object]));
		body.Setup(b => b.GetComponentInChildren<BoxCollider2D>()).Returns(collider.Object);
		setDeadBodies(body.Object);
		this.context.ResetRpcBuffers();

		// Act - IsAbilityUse & UseAbility picks up dead body
		bool canUse = role.IsAbilityUse();
		bool used = role.UseAbility();
		float alphaWhileCarried = rend.Object.color.a;
		bool colliderWhileCarried = collider.Object.enabled;

		// Act - AllReset drops body & restores alpha + collider
		role.AllReset(this.context.LocalPlayerMock.Object);
		float alphaAfterReset = rend.Object.color.a;
		bool colliderAfterReset = collider.Object.enabled;

		// Assert
		Assert.True(canUse);
		Assert.True(used);
		Assert.Equal(0.0f, alphaWhileCarried, 3);
		Assert.False(colliderWhileCarried);
		Assert.Equal(0.0f, alphaAfterReset, 3);
		Assert.True(colliderAfterReset);
		Assert.True(this.context.StartRpcCallCount >= 1);
		rend.VerifySet(r => r.color = It.IsAny<Color>(), Times.Exactly(2));
	}

	[Fact]
	public void CleanUp_AndAbilityRpc_CoverCarryDropAndMissingRoleBranches()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: true);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<CustomNetworkTransform> netTrans = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(netTrans.Object);

		// CleanUp with no body does nothing
		this.context.ResetRpcBuffers();
		role.CleanUp();
		int rpcWhenEmpty = this.context.StartRpcCallCount;

		// Missing role returns early
		Carrier.Ability(99, 1f, 2f, 2, true);

		// Carry via Ability RPC
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		Mock<Transform> bodyTrans = new(IntPtr.Zero);
		bodyTrans.SetupProperty(t => t.position);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns((byte)2);
		body.SetupGet(b => b.transform).Returns(bodyTrans.Object);
		body.SetupGet(b => b.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>(0));
		setDeadBodies(body.Object);
		Carrier.Ability(1, 3f, 4f, 2, true);

		int coroutineCalls = 0;
		MethodInfo startCoroutineMethod = typeof(MonoBehaviourExtensions).GetMethod(
			nameof(MonoBehaviourExtensions.StartCoroutine),
			[typeof(MonoBehaviour), typeof(IEnumerator)])!;
		using Hook hook = new(
			startCoroutineMethod,
			new StartCoroutineHook((orig, self, routine) =>
			{
				coroutineCalls++;
				return null!;
			}));

		// Act - CleanUp & Ability(isCarry: false) start drop coroutine
		role.CleanUp();
		Carrier.Ability(1, 3f, 4f, 2, false);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(0, rpcWhenEmpty);
		Assert.Equal(2, coroutineCalls);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	private static Carrier createInitializedCarrier(bool canReport)
	{
		Carrier role = new();
		role.CreateRoleAllOption();
		if (role.Loader.TryGet(Carrier.CarrierOption.CanReportOnCarry, out var opt) && opt is not null)
		{
			opt.Selection = canReport ? 1 : 0;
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
