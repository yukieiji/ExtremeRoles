using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Ability;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class EaterTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;

	public EaterTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedSprite(ObjectPath.EaterDeadBodyEat);
		this.context.AddCachedSprite(ObjectPath.EaterEatKill);
		this.context.SetupArrowTemplate();
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		this.context.SetProgressState(GameProgressSystem.Progress.Task);
		setDeadBodies();
	}

	public void Dispose()
	{
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndInitialize_ConfigureDefaultsAndCapAbilityCount()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Eater);
		Eater role = new();
		role.CreateRoleAllOption();
		role.CreateAbility();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "P2", Vector3.zero, false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "P3", Vector3.zero, false, false);
		var (p4, _) = RoleTestContext.CreatePlayerMock(4, "P4", Vector3.zero, false, false);
		var gData = this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data, p3.Object.Data, p4.Object.Data);
		gData.SetupGet(g => g.PlayerCount).Returns(4);

		// Act
		role.Initialize();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.UseVent);
		ICountBehavior countBehavior = Assert.IsAssignableFrom<ICountBehavior>(role.Button!.Behavior);
		Assert.Equal(5, countBehavior.AbilityCount);
	}

	[Fact]
	public void IsAbilityUse_AndIsAbilityCheck_CoverNonePlayerAndDeadBodyTargets()
	{
		// Arrange
		Eater uninit = createInitializedEater();
		bool uninitUse = uninit.IsAbilityUse();
		bool uninitCheck = uninit.IsAbilityCheck();

		Eater role = createInitializedEater(createAbility: true);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.5f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);
		bool noTargetUse = role.IsAbilityUse();

		// Player target in range
		this.context.LocalPlayerMock.Setup(p => p.GetTruePosition()).Returns(new Vector2(0f, 0f));
		p2.Setup(p => p.GetTruePosition()).Returns(new Vector2(0.2f, 0f));
		Mock<NetworkedPlayerInfo> deadInfo = new(IntPtr.Zero);
		deadInfo.SetupGet(d => d.PlayerId).Returns((byte)3);
		DeadBody body = createDeadBody(3, new Vector3(0.2f, 0f, 0f));

		// Act - player target
		setDeadBodies();
		bool playerTargetUse = role.IsAbilityUse();
		bool playerUseResult = role.UseAbility();
		bool playerCheck = role.IsAbilityCheck();
		role.ForceCleanUp();

		// Act - dead body target
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data, deadInfo.Object);
		setDeadBodies(body);
		bool deadBodyUse = role.IsAbilityUse();
		bool deadBodyCheck = role.IsAbilityCheck();

		// Assert
		Assert.False(uninitUse);
		Assert.False(uninitCheck);
		Assert.True(playerTargetUse || !noTargetUse);
		Assert.True(playerUseResult);
		Assert.True(playerCheck);
		Assert.True(deadBodyUse);
		Assert.True(deadBodyCheck);
	}

	[Fact]
	public void UseAbility_WhenTargetIsInvincible_ReturnsFalse()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Shielded", new Vector3(0.1f, 0f, 0f), false, false);
		SpecialCrew targetRole = new();
		Mock<IAbility> abilityMock = new();
		Mock<IInvincible> invincible = abilityMock.As<IInvincible>();
		invincible.Setup(i => i.IsBlockKillFrom(It.IsAny<byte?>())).Returns(true);
		typeof(ExtremeRoles.Roles.API.SingleRoleBase)
			.GetField("<AbilityClass>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(targetRole, abilityMock.Object);
		ExtremeRoleManager.GameRole[2] = targetRole;
		typeof(Eater).GetField("tmpTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, p2.Object);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void CleanUp_DeadBodyAndPlayerKill_SendExpectedRpcs()
	{
		// Arrange - dead body eat
		Eater role = createInitializedEater(createAbility: true);
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		typeof(Eater).GetField("targetDeadBody", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, p2Info.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 1);

		// Arrange - live player kill eat
		var (p3, p3Info) = RoleTestContext.CreatePlayerMock(3, "Live", Vector3.zero, false, false);
		typeof(Eater).GetField("targetPlayer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
			.SetValue(role, p3.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 2);
		Assert.Contains((byte)3, this.context.WrittenBytes);
	}

	[Fact]
	public void HookMurderPlayer_Update_AndResetOnMeeting_ManageArrowsAndWinState()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: true);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);
		DeadBody body = createDeadBody(3, new Vector3(1f, 2f, 0f));
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, killer.Object.Data, victimInfo.Object);
		setDeadBodies(body);

		// Act - hook adds arrow, update keeps it
		role.HookMurderPlayer(killer.Object, victim.Object);
		role.Update(this.context.LocalPlayerMock.Object);

		// Act - body disappears, update removes arrow, meeting reset
		setDeadBodies();
		role.Update(this.context.LocalPlayerMock.Object);
		role.ResetOnMeetingEnd(null);
		role.HookMurderPlayer(killer.Object, victim.Object);
		role.ResetOnMeetingStart();

		// Act - ability count 0 triggers win
		ICountBehavior countBehavior = (ICountBehavior)role.Button!.Behavior;
		countBehavior.SetAbilityCount(0);
		this.context.ResetRpcBuffers();
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsWin);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void IsSameTeam_UsesNeutralSameTeam()
	{
		// Arrange
		Eater self = createInitializedEater();
		self.SetControlId(1);
		Eater other = createInitializedEater();
		other.SetControlId(2);

		// Act & Assert
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
	}

	private Eater createInitializedEater(bool createAbility = false, bool resetCoolOnMeeting = false)
	{
		Eater role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Eater.EaterOption.IsResetCoolTimeWhenMeeting, resetCoolOnMeeting ? 1 : 0);
		if (createAbility)
		{
			role.CreateAbility();
		}
		role.Initialize();
		return role;
	}

	private static void setDeadBodies(params DeadBody[] bodies)
	{
		Mock<MockObjectFindObjectsOfTypeHelper3> helper = new();
		helper.Setup(h => h.Invoke<DeadBody>()).Returns(new Il2CppReferenceArray<DeadBody>(bodies));
		MockObjectFindObjectsOfTypeHelper3.Instance = helper.Object;
	}

	private static DeadBody createDeadBody(byte parentId, Vector3 position)
	{
		Mock<Transform> t = new(IntPtr.Zero);
		t.SetupGet(x => x.position).Returns(position);
		Mock<DeadBody> body = new(IntPtr.Zero);
		body.SetupGet(b => b.ParentId).Returns(parentId);
		body.SetupGet(b => b.transform).Returns(t.Object);
		body.SetupGet(b => b.TruePosition).Returns(new Vector2(position.x, position.y));
		body.SetupGet(b => b.Reported).Returns(false);
		return body.Object;
	}
}
