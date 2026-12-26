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

	private static readonly FieldInfo carryingBodyField = typeof(Carrier)
		.GetField("carringBody", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;
	private readonly MockPhysicsHelpersAnythingBetweenHelper? previousAnythingBetweenHelper;
	private readonly MockColorCtorHelper? previousColorCtorHelper;

	public CarrierTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.previousAnythingBetweenHelper = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.previousColorCtorHelper = MockColorCtorHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			Mock<MockColorCtorHelper> colorCtor = new();
			colorCtor
				.Setup(c => c.Invoke(ref It.Ref<Color>.IsAny, It.IsAny<float>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<float>()))
				.Callback((ref Color c, float r, float g, float b, float a) =>
				{
					c.r = r;
					c.g = g;
					c.b = b;
					c.a = a;
				});
			MockColorCtorHelper.Instance = colorCtor.Object;

			this.context.AddCachedSprite(ObjectPath.CarrierCarry);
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
		MockColorCtorHelper.Instance = this.previousColorCtorHelper!;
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
	public void IsAbilityUse_WhenDeadBodyInRange_ReturnsTrue()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: false);
		var (_, _, _) = setupDeadBody(2, new Vector3(0.2f, 0f, 0f), 0.8f);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_SetsAlphaZeroDisablesColliderAndSendsCarryRpc()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: false);
		ExtremeRoleManager.GameRole[1] = role;
		var (body, rend, collider) = setupDeadBody(2, new Vector3(0.2f, 0f, 0f), 0.8f);
		role.IsAbilityUse();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)1, (byte)2];
		bool[] expectedBools = [true];
		Assert.True(used);
		Assert.Same(body.Object, carryingBodyField.GetValue(role));
		Assert.Equal(0.0f, rend.Object.color.a, 3);
		Assert.False(collider.Object.enabled);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.Equal(expectedBools, this.context.WrittenBools);
	}

	[Fact]
	public void AllReset_DropsBodyRestoresOriginalAlphaAndEnablesCollider()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: false);
		ExtremeRoleManager.GameRole[1] = role;
		var (_, rend, collider) = setupDeadBody(2, new Vector3(0.2f, 0f, 0f), 0.8f);
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.Null(carryingBodyField.GetValue(role));
		Assert.Equal(0.8f, rend.Object.color.a, 3);
		Assert.True(collider.Object.enabled);
	}

	[Fact]
	public void CleanUp_WhenNoBodyCarried_DoesNotSendRpc()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: true);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void CleanUp_WhenBodyCarried_SendsDropRpcAndStartsCoroutine()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: true);
		ExtremeRoleManager.GameRole[1] = role;
		var (_, _, _) = setupDeadBody(2, Vector3.zero, 0.8f);
		role.IsAbilityUse();
		role.UseAbility();
		this.context.ResetRpcBuffers();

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

		// Act
		role.CleanUp();

		// Assert
		byte[] expectedBytes = [(byte)1, byte.MinValue];
		bool[] expectedBools = [false];
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
		Assert.Equal(expectedBools, this.context.WrittenBools);
		Assert.Equal(1, coroutineCalls);
	}

	[Fact]
	public void AbilityRpc_WhenRoleMissing_DoesNotSnapOrStartCoroutine()
	{
		// Arrange
		Mock<CustomNetworkTransform> netTrans = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(netTrans.Object);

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

		// Act
		Carrier.Ability(99, 1f, 2f, 2, true);

		// Assert
		Assert.Equal(0, coroutineCalls);
		netTrans.Verify(n => n.SnapTo(It.IsAny<Vector2>()), Times.Never);
	}

	[Fact]
	public void AbilityRpc_WhenIsCarryTrue_SnapsAndCarriesBody()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: true);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<CustomNetworkTransform> netTrans = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(netTrans.Object);
		var (body, rend, collider) = setupDeadBody(2, Vector3.zero, 0.8f);

		// Act
		Carrier.Ability(1, 3f, 4f, 2, true);

		// Assert
		Assert.Same(body.Object, carryingBodyField.GetValue(role));
		Assert.Equal(0.0f, rend.Object.color.a, 3);
		Assert.True(collider.Object.enabled);
		netTrans.Verify(n => n.SnapTo(It.Is<Vector2>(v => v.x == 3f && v.y == 4f)), Times.Once);
	}

	[Fact]
	public void AbilityRpc_WhenIsCarryFalse_SnapsAndStartsDropCoroutine()
	{
		// Arrange
		Carrier role = createInitializedCarrier(canReport: true);
		ExtremeRoleManager.GameRole[1] = role;
		Mock<CustomNetworkTransform> netTrans = new(IntPtr.Zero);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(netTrans.Object);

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

		// Act
		Carrier.Ability(1, 3f, 4f, 2, false);

		// Assert
		Assert.Equal(1, coroutineCalls);
		netTrans.Verify(n => n.SnapTo(It.Is<Vector2>(v => v.x == 3f && v.y == 4f)), Times.Once);
	}

	private (Mock<DeadBody> body, Mock<SpriteRenderer> rend, Mock<BoxCollider2D> collider) setupDeadBody(
		byte deadPlayerId,
		Vector3 pos,
		float initialAlpha)
	{
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(deadPlayerId, "Dead", pos, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);

		Mock<SpriteRenderer> rend = new(IntPtr.Zero);
		rend.SetupProperty(r => r.color, new Color(1f, 0f, 0f, initialAlpha));
		Mock<BoxCollider2D> collider = new(IntPtr.Zero);
		collider.SetupProperty(c => c.enabled, true);
		Mock<Transform> bodyTrans = new(IntPtr.Zero);
		bodyTrans.SetupProperty(t => t.position);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns(deadPlayerId);
		body.SetupGet(b => b.transform).Returns(bodyTrans.Object);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(pos.x, pos.y));
		body.SetupGet(b => b.Reported).Returns(false);
		body.SetupGet(b => b.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>([rend.Object]));
		body.Setup(b => b.GetComponentInChildren<BoxCollider2D>()).Returns(collider.Object);
		setDeadBodies(body.Object);
		return (body, rend, collider);
	}

	private Carrier createInitializedCarrier(bool canReport)
	{
		Carrier role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Carrier.CarrierOption.CanReportOnCarry, canReport ? 1 : 0);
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
