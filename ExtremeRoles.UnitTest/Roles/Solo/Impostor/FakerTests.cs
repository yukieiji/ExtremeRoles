using System;
using System.Collections.Generic;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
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
	private readonly MockRandomRandomRangeHelper2? previousRandomRangeIntHelper;

	public FakerTests()
	{
		this.previousGetKeyHelper = MockInputGetKeyHelper.Instance;
		this.previousGameManagerHelper = MockGameManagerget_InstanceHelper.Instance;
		this.previousRandomRangeIntHelper = MockRandomRandomRangeHelper2.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Faker);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			setHeldKeys();

			Mock<DeadBody> deadBodyPrefab = new(IntPtr.Zero);
			Mock<GameObject> deadBodyGo = new(IntPtr.Zero);
			Mock<Transform> deadBodyTrans = new(IntPtr.Zero);
			deadBodyTrans.SetupProperty(t => t.position);
			deadBodyGo.SetupGet(g => g.transform).Returns(deadBodyTrans.Object);
			deadBodyPrefab.SetupGet(d => d.gameObject).Returns(deadBodyGo.Object);
			deadBodyPrefab.SetupGet(d => d.bodyRenderers).Returns(new Il2CppReferenceArray<SpriteRenderer>(0));

			Mock<MockObjectInstantiateHelper7> inst7 = new();
			inst7.Setup(x => x.Invoke<DeadBody>(It.IsAny<DeadBody>())).Returns(deadBodyPrefab.Object);
			MockObjectInstantiateHelper7.Instance = inst7.Object;

			Mock<GameManager> gm = new(IntPtr.Zero);
			gm.SetupGet(g => g.deadBodyPrefab).Returns(new Il2CppReferenceArray<DeadBody>([deadBodyPrefab.Object]));
			Mock<MockGameManagerget_InstanceHelper> gmHelper = new();
			gmHelper.Setup(h => h.Invoke()).Returns(gm.Object);
			MockGameManagerget_InstanceHelper.Instance = gmHelper.Object;

			Mock<KillAnimation> killAnim = new(IntPtr.Zero);
			killAnim.SetupGet(a => a.BodyOffset).Returns(Vector3.zero);
			this.context.LocalPlayerMock.SetupGet(p => p.KillAnimations).Returns(new Il2CppReferenceArray<KillAnimation>([killAnim.Object]));
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockRandomRandomRangeHelper2.Instance = this.previousRandomRangeIntHelper!;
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
	public void IsAbilityUse_WhenShiftNotHeld_UsesDeadBodyGraphic()
	{
		// Arrange
		Faker role = createInitializedFaker();
		role.CreateAbility();
		setHeldKeys();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
		Assert.Equal("dummyDeadBody", role.Button.Behavior.Graphic.Text);
	}

	[Fact]
	public void IsAbilityUse_WhenShiftHeld_UsesPlayerGraphic()
	{
		// Arrange
		Faker role = createInitializedFaker();
		role.CreateAbility();
		setHeldKeys(KeyCode.LeftShift);

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
		Assert.Equal("dummyPlayer", role.Button.Behavior.Graphic.Text);
	}

	[Fact]
	public void UseAbility_WhenShiftNotHeld_SendsDeadBodyDummyRpcPayload()
	{
		// Arrange
		Faker role = createInitializedFaker();
		detachFakerSystem();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = setupCrewPlayer(2);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		setRandomRangeSequence(1);
		setHeldKeys();
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)ExtremeSystemType.FakerDummy, (byte)1, (byte)2, (byte)Faker.FakerDummyOps.DeadBody];
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.LastSentSystemBytes);
	}

	[Fact]
	public void UseAbility_WhenShiftHeld_SendsPlayerDummyRpcPayload()
	{
		// Arrange
		Faker role = createInitializedFaker();
		detachFakerSystem();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = setupCrewPlayer(2);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		setRandomRangeSequence(1);
		setHeldKeys(KeyCode.LeftShift);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)ExtremeSystemType.FakerDummy, (byte)1, (byte)2, (byte)Faker.FakerDummyOps.Player];
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.LastSentSystemBytes);
	}

	[Fact]
	public void UseAbility_WhenCtrlHeld_SkipsImpostorAtIndexZeroAndTargetsCrew()
	{
		// Arrange
		Faker role = createInitializedFaker();
		detachFakerSystem();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = setupCrewPlayer(2);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		setRandomRangeSequence(0, 1);
		setHeldKeys(KeyCode.LeftControl);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)ExtremeSystemType.FakerDummy, (byte)1, (byte)2, (byte)Faker.FakerDummyOps.DeadBody];
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.LastSentSystemBytes);
	}

	[Fact]
	public void UseAbility_WhenAltHeld_SkipsLocalPlayerAtIndexZeroAndTargetsCrew()
	{
		// Arrange
		Faker role = createInitializedFaker();
		detachFakerSystem();
		ExtremeRoleManager.GameRole[1] = role;
		var (_, p2Info) = setupCrewPlayer(2);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		setRandomRangeSequence(0, 1);
		setHeldKeys(KeyCode.LeftAlt);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)ExtremeSystemType.FakerDummy, (byte)1, (byte)2, (byte)Faker.FakerDummyOps.DeadBody];
		Assert.True(used);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.LastSentSystemBytes);
	}

	private static (Mock<PlayerControl> player, Mock<NetworkedPlayerInfo> info) setupCrewPlayer(byte playerId)
	{
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(playerId, "Crew", Vector3.zero, false, false);
		Mock<KillAnimation> killAnim = new(IntPtr.Zero);
		killAnim.SetupGet(a => a.BodyOffset).Returns(Vector3.zero);
		p2.SetupGet(p => p.KillAnimations).Returns(new Il2CppReferenceArray<KillAnimation>([killAnim.Object]));
		ExtremeRoleManager.GameRole[playerId] = new SpecialCrew();
		return (p2, p2Info);
	}

	private static void detachFakerSystem()
	{
		Dictionary<ExtremeSystemType, IExtremeSystemType> allSystems = (Dictionary<ExtremeSystemType, IExtremeSystemType>)
			typeof(ExtremeSystemTypeManager)
				.GetField("allSystems", BindingFlags.NonPublic | BindingFlags.Instance)!
				.GetValue(ExtremeSystemTypeManager.Instance)!;
		allSystems.Remove(ExtremeSystemType.FakerDummy);
	}

	private static void setRandomRangeSequence(params int[] values)
	{
		Mock<MockRandomRandomRangeHelper2> rng = new();
		var seq = rng.SetupSequence(r => r.Invoke(It.IsAny<int>(), It.IsAny<int>()));
		foreach (int value in values)
		{
			seq.Returns(value);
		}
		MockRandomRandomRangeHelper2.Instance = rng.Object;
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
