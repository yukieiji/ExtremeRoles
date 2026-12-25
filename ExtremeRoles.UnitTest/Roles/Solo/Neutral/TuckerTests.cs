using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.GameMode;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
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

	private readonly RoleTestContext context;
	private readonly MockDestroyableSingletonget_InstanceHelper<RoleManager>? previousRoleManagerHelper;

	public TuckerTests()
	{
		this.previousRoleManagerHelper = MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance;
		ExtremeGameModeManager.Create(AmongUs.GameOptions.GameModes.Normal);
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedRoleSpriteBundle(ExtremeRoleId.Tucker);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Mock<RoleManager> roleMgr = new(IntPtr.Zero);
		Mock<MockDestroyableSingletonget_InstanceHelper<RoleManager>> roleMgrHelper = new();
		roleMgrHelper.Setup(h => h.Invoke()).Returns(roleMgr.Object);
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = roleMgrHelper.Object;
	}

	public void Dispose()
	{
		MockDestroyableSingletonget_InstanceHelper<RoleManager>.Instance = this.previousRoleManagerHelper!;
		this.context.Dispose();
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
		TuckerRole role = createInitializedTucker();

		// Act
		Exception? ex = Record.Exception(() => role.Button = null);

		// Assert
		Assert.IsType<ArgumentException>(ex);
	}

	[Fact]
	public void RoleSpecificInit_RegistersShadowSystem_AndSetterAcceptsMultiModalButton()
	{
		// Arrange
		TuckerRole role = createInitializedTucker();
		ExtremeRoles.Module.Ability.ExtremeMultiModalAbilityButton fakeButton =
			(ExtremeRoles.Module.Ability.ExtremeMultiModalAbilityButton)RuntimeHelpers.GetUninitializedObject(
				typeof(ExtremeRoles.Module.Ability.ExtremeMultiModalAbilityButton));

		// Act
		role.Button = fakeButton;

		// Assert
		Assert.Same(fakeButton, role.Button);
		Assert.True(ExtremeSystemTypeManager.Instance.TryGet<TuckerShadowSystem>(TuckerShadowSystem.Type, out _));
	}

	[Fact]
	public void TargetToChimera_AndRemoveChimera_ManageChimeraLifecycle()
	{
		// Arrange
		TuckerRole role = createInitializedTucker();
		role.SetControlId(7);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);

		// Act
		TuckerRole.TargetToChimera(1, 2);
		bool replaced = ExtremeRoleManager.GameRole[2] is ChimeraRole;
		Color seeColor = role.GetTargetRoleSeeColor(ExtremeRoleManager.GameRole[2], 2);
		bool sameTeam = role.IsSameTeam(ExtremeRoleManager.GameRole[2]);

		TuckerRole.RemoveChimera(1, 2);
		HashSet<byte> chimeras = (HashSet<byte>)chimeraField.GetValue(role)!;

		// Assert
		Assert.True(replaced);
		Assert.Equal(role.Core.Color, seeColor);
		Assert.True(sameTeam);
		Assert.Empty(chimeras);
	}

	[Fact]
	public void ExiledAction_AndRolePlayerKilledAction_KillOrExileChimerasWhenWithDeathEnabled()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(deathWithChimera: true);
		role.SetControlId(5);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Chimera", Vector3.zero, false, false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(3, "Killer", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		TuckerRole.TargetToChimera(1, 2);
		p2.Setup(p => p.Exiled());

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, killer.Object);
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);
		role.AllReset(this.context.LocalPlayerMock.Object);

		// Assert
		p2.Verify(p => p.Exiled(), Times.Once);
		HashSet<byte> chimeras = (HashSet<byte>)chimeraField.GetValue(role)!;
		Assert.Empty(chimeras);
	}

	[Fact]
	public void IsSameTeam_AndUpdate_HandleDisconnectedChimeraAndTeamCheck()
	{
		// Arrange
		TuckerRole self = createInitializedTucker();
		self.SetControlId(1);
		TuckerRole other = createInitializedTucker();
		other.SetControlId(2);
		self.Button = (ExtremeRoles.Module.Ability.ExtremeMultiModalAbilityButton)RuntimeHelpers.GetUninitializedObject(
			typeof(ExtremeRoles.Module.Ability.ExtremeMultiModalAbilityButton));
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Disc", Vector3.zero, false, true);
		HashSet<byte> chimeras = (HashSet<byte>)chimeraField.GetValue(self)!;
		chimeras.Add(2);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);
		typeof(TuckerRole).GetField("createBehavior", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(self, null);
		this.context.ResetRpcBuffers();

		// Act
		self.Update(this.context.LocalPlayerMock.Object);
		self.HookRevive(p2.Object);

		// Assert
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
		Assert.False(self.IsSameTeam(new SpecialCrew()));
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void PrivateAbilityMethods_AndEdgeBranches_CoverChimeraAndShadowPaths()
	{
		// Arrange
		TuckerRole role = createInitializedTucker(deathWithChimera: false);
		role.SetControlId(1);
		ExtremeRoleManager.GameRole[1] = role;
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Crew", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		MethodInfo isCreateMethod = typeof(TuckerRole).GetMethod("isCreateChimera", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo createMethod = typeof(TuckerRole).GetMethod("createChimera", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo isRemoveMethod = typeof(TuckerRole).GetMethod("isRemoveShadow", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo startRemoveMethod = typeof(TuckerRole).GetMethod("startRemove", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo isRemovingMethod = typeof(TuckerRole).GetMethod("isRemoving", BindingFlags.NonPublic | BindingFlags.Instance)!;
		MethodInfo removeMethod = typeof(TuckerRole).GetMethod("remove", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act - missing role early returns
		TuckerRole.TargetToChimera(99, 2);
		TuckerRole.RemoveChimera(99, 2);

		// Act - create Chimera ability flow (with createBehavior null -> returns false)
		bool canCreate = (bool)isCreateMethod.Invoke(role, null)!;
		bool createWithoutBehavior = (bool)createMethod.Invoke(role, null)!;

		// Act - remove shadow ability flow
		bool canRemoveEmpty = (bool)isRemoveMethod.Invoke(role, null)!;
		bool startedRemove = (bool)startRemoveMethod.Invoke(role, null)!;
		bool removingSamePos = (bool)isRemovingMethod.Invoke(role, null)!;
		this.context.ResetRpcBuffers();
		removeMethod.Invoke(role, null);
		int removeRpcCount = this.context.StartRpcCallCount;

		// Act - deathWithChimera false leaves chimera alive on exile/kill
		TuckerRole.TargetToChimera(1, 2);
		p2.Setup(p => p.Exiled());
		role.ExiledAction(this.context.LocalPlayerMock.Object);
		role.RolePlayerKilledAction(this.context.LocalPlayerMock.Object, p2.Object);

		// Assert
		Assert.True(canCreate);
		Assert.False(createWithoutBehavior);
		Assert.False(canRemoveEmpty);
		Assert.True(startedRemove);
		Assert.True(removingSamePos);
		Assert.True(removeRpcCount >= 1);
		p2.Verify(p => p.Exiled(), Times.Never);
	}

	private TuckerRole createInitializedTucker(bool deathWithChimera = false)
	{
		TuckerRole role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, KillerCommonOption.HasOtherKillCool, 1);
		this.context.SetOptionSelection(role.Loader, TuckerRole.Option.TuckerDeathWithChimera, deathWithChimera ? 1 : 0);
		role.Initialize();
		return role;
	}
}
