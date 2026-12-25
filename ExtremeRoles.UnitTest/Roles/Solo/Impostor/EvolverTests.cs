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
public sealed class EvolverTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockPhysicsHelpersAnythingBetweenHelper? previousAnythingBetweenHelper;

	public EvolverTests()
	{
		this.previousAnythingBetweenHelper = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.EvolverEvolved);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Mock<MockPhysicsHelpersAnythingBetweenHelper> ab = new();
		ab.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>())).Returns(false);
		MockPhysicsHelpersAnythingBetweenHelper.Instance = ab.Object;
	}

	public void Dispose()
	{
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
	public void AbilityFlow_ChecksBodyReducesKillCoolAndCleansBody()
	{
		// Arrange
		Evolver role = createInitializedEvolver(withAnim: true, cleanBody: true);
		role.CreateAbility();
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", new Vector3(0.2f, 0f, 0f), true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns((byte)2);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(0.2f, 0f));
		body.SetupGet(b => b.Reported).Returns(false);
		Mock<Collider2D> col = new(IntPtr.Zero);
		col.Setup(c => c.CompareTag("DeadBody")).Returns(true);
		col.Setup(c => c.GetComponent<DeadBody>()).Returns(body.Object);
		Mock<MockPhysics2DOverlapCircleAllHelper> overlap = new();
		overlap.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>([col.Object]));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlap.Object;
		float beforeCool = role.KillCoolTime;
		this.context.ResetRpcBuffers();

		// Act
		var prevFind = MockObjectFindObjectsOfTypeHelper3.Instance;
		Mock<MockObjectFindObjectsOfTypeHelper3> findHelper = new();
		findHelper.Setup(h => h.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(0));
		MockObjectFindObjectsOfTypeHelper3.Instance = findHelper.Object;
		bool canUse;
		bool used;
		bool checkSameBody;
		float afterCool;
		bool checkNoBody;
		try
		{
			canUse = role.IsAbilityUse();
			used = role.UseAbility();
			checkSameBody = role.CheckAbility();
			role.CleanUp();
			afterCool = role.KillCoolTime;
			role.ForceCleanUp();

			// Check empty body returns false
			overlap.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
				.Returns(new Il2CppReferenceArray<Collider2D>(0));
			checkNoBody = role.CheckAbility();
			role.ResetOnMeetingStart();
			role.ResetOnMeetingEnd(null);
		}
		finally
		{
			MockObjectFindObjectsOfTypeHelper3.Instance = prevFind!;
		}

		// Assert
		Assert.True(canUse);
		Assert.True(used);
		Assert.True(checkSameBody);
		Assert.False(checkNoBody);
		Assert.True(afterCool < beforeCool);
		Assert.True(this.context.StartRpcCallCount >= 2);
	}

	[Fact]
	public void CleanUp_WithoutAnimationOrCleanBody_StillReducesKillCool()
	{
		// Arrange
		Evolver role = createInitializedEvolver(withAnim: false, cleanBody: false);
		role.CreateAbility();
		float beforeCool = role.KillCoolTime;
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(role.KillCoolTime < beforeCool);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	private Evolver createInitializedEvolver(bool withAnim, bool cleanBody)
	{
		Evolver role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, ExtremeRoles.Roles.API.KillerCommonOption.HasOtherKillCool, 1);
		this.context.SetOptionSelection(role.Loader, Evolver.EvolverOption.IsEvolvedAnimation, withAnim ? 1 : 0);
		this.context.SetOptionSelection(role.Loader, Evolver.EvolverOption.IsEatingEndCleanBody, cleanBody ? 1 : 0);
		role.Initialize();
		return role;
	}
}
