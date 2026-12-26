using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class EvolverTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockPhysicsHelpersAnythingBetweenHelper? previousAnythingBetweenHelper;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;

	public EvolverTests()
	{
		this.previousAnythingBetweenHelper = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.EvolverEvolved);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			Mock<MockPhysicsHelpersAnythingBetweenHelper> ab = new();
			ab.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>())).Returns(false);
			MockPhysicsHelpersAnythingBetweenHelper.Instance = ab.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
		MockPhysicsHelpersAnythingBetweenHelper.Instance = this.previousAnythingBetweenHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Evolver);
		Evolver role = createInitializedEvolver(withAnim: false, cleanBody: false);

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
		Evolver role = createInitializedEvolver(withAnim: true, cleanBody: true);
		setupDeadBody(2, new Vector3(0.2f, 0f, 0f));

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
		Assert.NotNull(role.targetBody);
	}

	[Fact]
	public void UseAbility_SetsEatingBodyId()
	{
		// Arrange
		Evolver role = createInitializedEvolver(withAnim: true, cleanBody: true);
		setupDeadBody(2, new Vector3(0.2f, 0f, 0f));
		role.IsAbilityUse();

		// Act
		bool used = role.UseAbility();

		// Assert
		Assert.True(used);
		Assert.Equal((byte)2, role.eatingBodyId);
	}

	[Fact]
	public void CheckAbility_WhenSameBodyInRange_ReturnsTrueAndSetsEatingText()
	{
		// Arrange
		Evolver role = createInitializedEvolver(withAnim: true, cleanBody: true);
		role.CreateAbility();
		setupDeadBody(2, new Vector3(0.2f, 0f, 0f));
		role.IsAbilityUse();
		role.UseAbility();

		// Act
		bool result = role.CheckAbility();

		// Assert
		Assert.True(result);
		Assert.Equal("eating", role.Button.Behavior.Graphic.Text);
	}

	[Fact]
	public void CheckAbility_WhenNoBodyInRange_ReturnsFalseAndRestoresDefaultText()
	{
		// Arrange
		Evolver role = createInitializedEvolver(withAnim: true, cleanBody: true);
		role.CreateAbility();
		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>(0));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;

		// Act
		bool result = role.CheckAbility();

		// Assert
		Assert.False(result);
		Assert.Equal("evolve", role.Button.Behavior.Graphic.Text);
	}

	[Fact]
	public void ForceCleanUp_ClearsTargetBody()
	{
		// Arrange
		Evolver role = createInitializedEvolver(withAnim: true, cleanBody: true);
		setupDeadBody(2, new Vector3(0.2f, 0f, 0f));
		role.IsAbilityUse();

		// Act
		role.ForceCleanUp();

		// Assert
		Assert.Null(role.targetBody);
	}

	[Fact]
	public void CleanUp_WithAnimationAndCleanBody_SendsExpectedRpcsAndReducesKillCool()
	{
		// Arrange
		Evolver role = createInitializedEvolver(withAnim: true, cleanBody: true);
		role.CreateAbility();
		setupDeadBody(2, new Vector3(0.2f, 0f, 0f));
		role.IsAbilityUse();
		role.UseAbility();
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(h => h.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;
		float beforeCool = role.KillCoolTime;
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		byte[] expectedBytes = [(byte)1, (byte)1, byte.MaxValue, (byte)2];
		Assert.Equal(beforeCool * 0.9f, role.KillCoolTime, 2);
		Assert.True(role.CanKill);
		Assert.Equal("evolve", role.Button.Behavior.Graphic.Text);
		Assert.Equal(2, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
	}

	[Fact]
	public void CleanUp_WithoutAnimationOrCleanBody_ReducesKillCoolWithoutRpc()
	{
		// Arrange
		Evolver role = createInitializedEvolver(withAnim: false, cleanBody: false);
		role.CreateAbility();
		float beforeCool = role.KillCoolTime;
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(beforeCool * 0.9f, role.KillCoolTime, 2);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	private void setupDeadBody(byte deadPlayerId, Vector3 pos)
	{
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(deadPlayerId, "Dead", pos, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns(deadPlayerId);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(pos.x, pos.y));
		body.SetupGet(b => b.Reported).Returns(false);
		Mock<Collider2D> col = new(IntPtr.Zero);
		col.Setup(c => c.CompareTag("DeadBody")).Returns(true);
		col.Setup(c => c.GetComponent<DeadBody>()).Returns(body.Object);
		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>([col.Object]));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;
	}

	private Evolver createInitializedEvolver(bool withAnim, bool cleanBody)
	{
		Evolver role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, KillerCommonOption.HasOtherKillCool, 1);
		this.context.SetOptionSelection(role.Loader, Evolver.EvolverOption.IsEvolvedAnimation, withAnim ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Evolver.EvolverOption.IsEatingEndCleanBody, cleanBody ? 1 : 0);
		role.Initialize();
		return role;
	}
}
