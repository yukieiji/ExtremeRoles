using System;
using System.Collections.Generic;
using System.Reflection;

using Hazel;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral.Tucker;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TuckerTests : IDisposable
{
	private static readonly FieldInfo chimeraField = typeof(TuckerRole)
		.GetField("chimera", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo createBehaviorField = typeof(TuckerRole)
		.GetField("createBehavior", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo isCreateChimeraMethod = typeof(TuckerRole)
		.GetMethod("isCreateChimera", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo createChimeraMethod = typeof(TuckerRole)
		.GetMethod("createChimera", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo isRemoveShadowMethod = typeof(TuckerRole)
		.GetMethod("isRemoveShadow", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo startRemoveMethod = typeof(TuckerRole)
		.GetMethod("startRemove", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo isRemovingMethod = typeof(TuckerRole)
		.GetMethod("isRemoving", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly MethodInfo removeMethod = typeof(TuckerRole)
		.GetMethod("remove", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockDestroyableSingletonget_InstanceHelper<RoleManager>? previousRoleManagerHelper;

	public TuckerTests()
	{
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		this.context = new RoleTestContext();
		try
		{
			Mock<AmongUs.GameOptions.NormalGameOptionsV12> normalOpt = new(IntPtr.Zero);
			normalOpt.SetupGet(o => o.KillCooldown).Returns(25.0f);
			Mock<GameOptionsManager> optMgr = new(IntPtr.Zero);
			optMgr.SetupGet(m => m.currentNormalGameOptions).Returns(normalOpt.Object);
			optMgr.SetupGet(m => m.CurrentGameOptions).Returns(GameOptionsManager.Instance.CurrentGameOptions);
			Mock<MockGameOptionsManagerget_InstanceHelper> optHelper = new();
			optHelper.Setup(h => h.Invoke()).Returns(optMgr.Object);
			MockGameOptionsManagerget_InstanceHelper.Instance = optHelper.Object;
			this.context.EnsureShipState();
			this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Tucker);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			Mock<RoleManager> roleMgr = new(IntPtr.Zero);
			Mock<MockDestroyableSingletonget_InstanceHelper<RoleManager>> roleMgrHelper = new();
			roleMgrHelper.Setup(h => h.Invoke()).Returns(roleMgr.Object);
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = roleMgrHelper.Object;
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		try
		{
			MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
		}
		finally
		{
			this.context.Dispose();
		}
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Tucker);
		TuckerRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(ExtremeRoleId.Tucker, role.Core.Id);
	}

	[Fact]
	public void ButtonSetter_WhenNotMultiModal_ThrowsArgumentException()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);

		// Act
		Exception? ex = Record.Exception(() => role.Button = null);

		// Assert
		Assert.IsType<ArgumentException>(ex);
	}

	[Fact]
	public void Initialize_RegistersShadowSystem()
	{
		// Arrange
		TuckerRole role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();

		// Assert
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<TuckerShadowSystem>(TuckerShadowSystem.Type, out _));
	}

	[Fact]
	public void ButtonSetter_WhenMultiModal_AssignsButton()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		ExtremeMultiModalAbilityButton button = createMultiModalButton();

		// Act
		role.Button = button;

		// Assert
		Assert.Same(button, role.Button);
	}

	[Fact]
	public void TargetToChimera_ReplacesRoleWithChimeraAndTracksIt()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		role.SetControlId(7);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);

		// Act
		TuckerRole.TargetToChimera(1, 2);

		// Assert
		Assert.IsType<ChimeraRole>(ExtremeRoleManager.GameRole[2]);
		HashSet<byte> chimeras = (HashSet<byte>)chimeraField.GetValue(role)!;
		Assert.Contains((byte)2, chimeras);
	}

	[Fact]
	public void GetTargetRoleSeeColor_WhenChimeraMatchesControlId_ReturnsTuckerColor()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		role.SetControlId(7);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);

		// Act
		Color seeColor = role.GetTargetRoleSeeColor(ExtremeRoleManager.GameRole[2], 2);

		// Assert
		Assert.Equal(role.Core.Color, seeColor);
	}

	[Fact]
	public void IsSameTeam_WhenChimeraMatchesControlId_ReturnsTrue()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		role.SetControlId(7);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);

		// Act
		bool sameTeam = role.IsSameTeam(ExtremeRoleManager.GameRole[2]);

		// Assert
		Assert.True(sameTeam);
	}

	[Fact]
	public void RemoveChimera_RemovesChimeraFromSet()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		role.SetControlId(7);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);

		// Act
		TuckerRole.RemoveChimera(1, 2);

		// Assert
		HashSet<byte> chimeras = (HashSet<byte>)chimeraField.GetValue(role)!;
		Assert.Empty(chimeras);
	}

	[Fact]
	public void TargetToChimera_WhenTuckerMissing_DoesNotConvertRole()
	{
		// Arrange
		SpecialCrew original = new();
		ExtremeRoleManager.GameRole[2] = original;

		// Act
		TuckerRole.TargetToChimera(99, 2);

		// Assert
		Assert.Same(original, ExtremeRoleManager.GameRole[2]);
	}

	[Fact]
	public void RemoveChimera_WhenTuckerMissing_DoesNotModifyExistingTucker()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		role.SetControlId(7);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);

		// Act
		TuckerRole.RemoveChimera(99, 2);

		// Assert
		HashSet<byte> chimeras = (HashSet<byte>)chimeraField.GetValue(role)!;
		Assert.Contains((byte)2, chimeras);
	}

	[Fact]
	public void ExiledAction_WhenWithDeathEnabled_ExilesChimera()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(true);
		role.SetControlId(5);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);
		p2.Setup(p => p.Exiled());

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		p2.Verify(p => p.Exiled(), Times.Once);
	}

	[Fact]
	public void ExiledAction_WhenWithDeathDisabled_DoesNotExileChimera()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		role.SetControlId(5);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);
		p2.Setup(p => p.Exiled());

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		p2.Verify(p => p.Exiled(), Times.Never);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenWithDeathEnabled_MurdersChimera()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(true);
		role.SetControlId(5);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);
		p2.Setup(p => p.MurderPlayer(It.IsAny<PlayerControl>(), It.IsAny<MurderResultFlags>()));

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		p2.Verify(p => p.MurderPlayer(p2.Object, It.IsAny<MurderResultFlags>()), Times.Once);
	}

	[Fact]
	public void RolePlayerKilledAction_WhenWithDeathDisabled_DoesNotMurderChimera()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		role.SetControlId(5);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);
		p2.Setup(p => p.MurderPlayer(It.IsAny<PlayerControl>(), It.IsAny<MurderResultFlags>()));

		// Act
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);

		// Assert
		p2.Verify(p => p.MurderPlayer(It.IsAny<PlayerControl>(), It.IsAny<MurderResultFlags>()), Times.Never);
	}

	[Fact]
	public void AllReset_ClearsChimeraSet()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		role.SetControlId(5);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);

		// Act
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		HashSet<byte> chimeras = (HashSet<byte>)chimeraField.GetValue(role)!;
		Assert.Empty(chimeras);
	}

	[Fact]
	public void Update_WhenChimeraDisconnectedAndNoCreateBehavior_SendsRemoveChimeraRpc()
	{
		// Arrange
		TuckerRole self = createInitializedTucker(false);
		self.SetControlId(1);
		self.Button = createMultiModalButton();
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Disc", Vector3.zero, false, true);
		HashSet<byte> chimeras = (HashSet<byte>)chimeraField.GetValue(self)!;
		chimeras.Add(2);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		createBehaviorField.SetValue(self, null);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		self.Update(this.context.LocalPlayerMock.Object);

		// Assert
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.ReplaceRole,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal(
			[(byte)1, (byte)2, (byte)ExtremeRoleManager.ReplaceOperation.RemoveChimera],
			this.context.WrittenBytes);
	}

	[Fact]
	public void IsSameTeam_WithSameControlId_ReturnsTrue()
	{
		// Arrange
		TuckerRole self = createInitializedTucker(false);
		self.SetControlId(1);

		// Act
		bool sameTeam = self.IsSameTeam(self);

		// Assert
		Assert.True(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithDifferentControlId_ReturnsFalse()
	{
		// Arrange
		TuckerRole self = createInitializedTucker(false);
		self.SetControlId(1);
		TuckerRole other = createInitializedTucker(false);
		other.SetControlId(2);

		// Act
		bool sameTeam = self.IsSameTeam(other);

		// Assert
		Assert.False(sameTeam);
	}

	[Fact]
	public void IsSameTeam_WithCrewmate_ReturnsFalse()
	{
		// Arrange
		TuckerRole self = createInitializedTucker(false);
		self.SetControlId(1);

		// Act
		bool sameTeam = self.IsSameTeam(new SpecialCrew());

		// Assert
		Assert.False(sameTeam);
	}

	[Fact]
	public void IsCreateChimera_WhenTargetInRange_ReturnsTrue()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canCreate = (bool)isCreateChimeraMethod.Invoke(role, null)!;

		// Assert
		Assert.True(canCreate);
	}

	[Fact]
	public void CreateChimera_WhenCreateBehaviorNull_ReturnsFalse()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		createBehaviorField.SetValue(role, null);

		// Act
		bool created = (bool)createChimeraMethod.Invoke(role, null)!;

		// Assert
		Assert.False(created);
	}

	[Fact]
	public void IsRemoveShadow_WhenNoShadowsExist_ReturnsFalse()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);

		// Act
		bool canRemove = (bool)isRemoveShadowMethod.Invoke(role, null)!;

		// Assert
		Assert.False(canRemove);
	}

	[Fact]
	public void StartRemove_WhenLocalPlayerExists_ReturnsTrue()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);

		// Act
		bool started = (bool)startRemoveMethod.Invoke(role, null)!;

		// Assert
		Assert.True(started);
	}

	[Fact]
	public void IsRemoving_WhenPlayerAtStartPosition_ReturnsTrue()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		startRemoveMethod.Invoke(role, null);

		// Act
		bool removing = (bool)isRemovingMethod.Invoke(role, null)!;

		// Assert
		Assert.True(removing);
	}

	[Fact]
	public void Remove_SendsTuckerShadowRemoveSystemRpc()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(false);
		ExtremeRoleManager.GameRole[1] = role;
		isRemoveShadowMethod.Invoke(role, null);
		startRemoveMethod.Invoke(role, null);
		this.context.ResetRpcBuffers();
		this.context.ClientMock.Invocations.Clear();

		// Act
		removeMethod.Invoke(role, null);

		// Assert
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UpdateExtremeSystemType,
				SendOption.Reliable,
				-1),
			Times.Once);
		Assert.Equal(
			[(byte)ExtremeSystemType.TuckerShadow, (byte)TuckerShadowSystem.Ops.Remove, (byte)1],
			this.context.LastSentSystemBytes);
		Assert.Equal([int.MaxValue], this.context.LastSentSystemPackedInts);
	}

	private TuckerRole createInitializedTucker(bool deathWithChimera)
	{
		TuckerRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, KillerCommonOption.HasOtherKillCool, 1);
		this.context.SetOptionSelection(role.Loader, TuckerRole.Option.TuckerDeathWithChimera, deathWithChimera ? 1 : 0);
		role.Initialize();
		return role;
	}

	private static ExtremeMultiModalAbilityButton createMultiModalButton()
	{
		Mock<IButtonAutoActivator> activator = new();
		activator.Setup(a => a.IsActive()).Returns(true);

		Mock<Sprite> sprite = new(IntPtr.Zero);
		CountBehavior behavior = new(
			"createChimera",
			sprite.Object,
			() => true,
			() => true);

		Mock<Transform> multiTransform = new(IntPtr.Zero);
		Mock<SpriteRenderer> spriteRenderer = new(IntPtr.Zero);
		Mock<GameObject> multiGo = new(IntPtr.Zero);
		multiGo.SetupGet(g => g.transform).Returns(multiTransform.Object);
		multiGo.Setup(g => g.AddComponent<SpriteRenderer>()).Returns(spriteRenderer.Object);

		Mock<IUnityObjectFactory> factory = new();
		factory.Setup(f => f.CreateGameObject(It.IsAny<string>())).Returns(multiGo.Object);

		Mock<ISpriteLoader> spriteLoader = new();
		spriteLoader
			.Setup(s => s.LoadSprite(It.IsAny<string>(), It.IsAny<string>()))
			.Returns(sprite.Object);

		List<BehaviorBase> behaviors = [behavior];
		return new ExtremeMultiModalAbilityButton(
			behaviors,
			activator.Object,
			KeyCode.F,
			factory.Object,
			spriteLoader.Object);
	}
}
