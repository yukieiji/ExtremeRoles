using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class FakerTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockInputGetKeyHelper? previousGetKeyHelper;
	private readonly MockGameManagerget_InstanceHelper? previousGameManagerHelper;

	public FakerTests()
	{
		this.previousGetKeyHelper = MockInputGetKeyHelper.Instance;
		this.previousGameManagerHelper = MockGameManagerget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Faker);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		setHeldKeys();

		Mock<DeadBody> deadBodyPrefab = new(IntPtr.Zero);
		Mock<GameObject> deadBodyGo = new(IntPtr.Zero);
		Mock<Transform> deadBodyTrans = new(IntPtr.Zero);
		deadBodyTrans.SetupProperty(t => t.position);
		deadBodyGo.SetupGet(g => g.transform).Returns(deadBodyTrans.Object);
		deadBodyPrefab.SetupGet(d => d.gameObject).Returns(deadBodyGo.Object);
		deadBodyPrefab.SetupGet(d => d.bodyRenderers).Returns(
			new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<SpriteRenderer>(0));

		Mock<MockObjectInstantiateHelper7> inst7 = new();
		inst7.Setup(x => x.Invoke<DeadBody>(It.IsAny<DeadBody>())).Returns(deadBodyPrefab.Object);
		MockObjectInstantiateHelper7.Instance = inst7.Object;

		Mock<GameManager> gm = new(IntPtr.Zero);
		gm.SetupGet(g => g.deadBodyPrefab).Returns(
			new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<DeadBody>([deadBodyPrefab.Object]));
		Mock<MockGameManagerget_InstanceHelper> gmHelper = new();
		gmHelper.Setup(h => h.Invoke()).Returns(gm.Object);
		MockGameManagerget_InstanceHelper.Instance = gmHelper.Object;

		Mock<KillAnimation> killAnim = new(IntPtr.Zero);
		killAnim.SetupGet(a => a.BodyOffset).Returns(Vector3.zero);
		this.context.LocalPlayerMock.SetupGet(p => p.KillAnimations).Returns(
			new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<KillAnimation>([killAnim.Object]));
	}

	public void Dispose()
	{
		MockGameManagerget_InstanceHelper.Instance = this.previousGameManagerHelper!;
		MockInputGetKeyHelper.Instance = this.previousGetKeyHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_RegistersFakerDummySystem()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Faker);
		Faker role = new();

		// Act
		role.CreateRoleAllOption();
		role.Initialize();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Faker.Option, bool>(Faker.Option.SeeDummyMerlin));
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<FakerDummySystem>(ExtremeSystemType.FakerDummy, out _));
	}

	[Fact]
	public void CreateAbility_AndIsAbilityUse_SwitchGraphicByShiftKey()
	{
		// Arrange
		Faker role = createInitializedFaker();
		role.CreateAbility();

		// Act - default (DeadBody mode)
		setHeldKeys();
		bool deadBodyCanUse = role.IsAbilityUse();
		string deadBodyText = role.Button.Behavior.Graphic.Text;

		// Act - Shift held (Player mode)
		setHeldKeys(KeyCode.LeftShift);
		bool playerCanUse = role.IsAbilityUse();
		string playerText = role.Button.Behavior.Graphic.Text;

		// Assert
		Assert.NotNull(role.Button);
		Assert.True(deadBodyCanUse);
		Assert.True(playerCanUse);
		Assert.NotEqual(deadBodyText, playerText);
	}

	[Fact]
	public void UseAbility_SendsDeadBodyAndPlayerDummyRpcs_AndHandlesMeetingResets()
	{
		// Arrange
		Faker role = createInitializedFaker();
		var allSystems = (System.Collections.Generic.Dictionary<ExtremeSystemType, ExtremeRoles.Module.Interface.IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.FakerDummy);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		Mock<KillAnimation> killAnim = new(IntPtr.Zero);
		killAnim.SetupGet(a => a.BodyOffset).Returns(Vector3.zero);
		p2.SetupGet(p => p.KillAnimations).Returns(
			new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<KillAnimation>([killAnim.Object]));
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		this.context.ResetRpcBuffers();

		// Act - DeadBody mode (no shift)
		setHeldKeys();
		bool deadBodyUsed = role.UseAbility();
		int rpcAfterDeadBody = this.context.StartRpcCallCount;

		// Act - Player mode (Shift)
		setHeldKeys(KeyCode.LeftShift);
		bool playerUsed = role.UseAbility();
		int rpcAfterPlayer = this.context.StartRpcCallCount;

		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.True(deadBodyUsed);
		Assert.True(playerUsed);
		Assert.True(rpcAfterDeadBody >= 1);
		Assert.True(rpcAfterPlayer > rpcAfterDeadBody);
	}

	[Fact]
	public void UseAbility_WhenCtrlOrAltHeld_SkipsExcludedTargets()
	{
		// Arrange
		Faker role = createInitializedFaker();
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", Vector3.zero, false, false);
		Mock<KillAnimation> killAnim = new(IntPtr.Zero);
		killAnim.SetupGet(a => a.BodyOffset).Returns(Vector3.zero);
		p2.SetupGet(p => p.KillAnimations).Returns(
			new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<KillAnimation>([killAnim.Object]));
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(p2Info.Object, this.context.LocalPlayerInfoMock.Object);
		this.context.ResetRpcBuffers();

		// Act - Ctrl (exclude imp) & Alt (exclude me) pick index 0 (Crew)
		var allSystems = (System.Collections.Generic.Dictionary<ExtremeSystemType, ExtremeRoles.Module.Interface.IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.FakerDummy);
		setHeldKeys(KeyCode.LeftControl);
		bool ctrlUsed = role.UseAbility();
		setHeldKeys(KeyCode.LeftAlt);
		bool altUsed = role.UseAbility();

		// Assert
		Assert.True(ctrlUsed);
		Assert.True(altUsed);
		Assert.True(this.context.StartRpcCallCount >= 2);
	}

	private static Faker createInitializedFaker()
	{
		Faker role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}

	private static void setHeldKeys(params KeyCode[] keys)
	{
		Mock<MockInputGetKeyHelper> helper = new();
		helper.Setup(h => h.Invoke(It.IsAny<KeyCode>()))
			.Returns((KeyCode code) => Array.IndexOf(keys, code) >= 0);
		MockInputGetKeyHelper.Instance = helper.Object;
	}
}
