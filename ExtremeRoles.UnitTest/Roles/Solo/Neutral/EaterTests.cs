using System;
using System.Reflection;

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.Ability.ModeSwitcher;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Ability;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class EaterTests : IDisposable
{
	private static readonly FieldInfo targetDeadBodyField = typeof(Eater)
		.GetField("targetDeadBody", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo targetPlayerField = typeof(Eater)
		.GetField("targetPlayer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo modeFactoryField = typeof(Eater)
		.GetField("modeFactory", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private readonly RoleTestContext context;
	private readonly MockObjectFindObjectsOfTypeHelper3? previousFindObjectsHelper;

	public EaterTests()
	{
		this.previousFindObjectsHelper = MockObjectFindObjectsOfTypeHelper3.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.EnsureShipState();
			this.context.AddCachedSprite(ObjectPath.EaterDeadBodyEat);
			this.context.AddCachedSprite(ObjectPath.EaterEatKill);
			this.context.SetupArrowTemplate();
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
			this.context.SetProgressState(GameProgressSystem.Progress.Task);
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
		MockObjectFindObjectsOfTypeHelper3.Instance = this.previousFindObjectsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Eater);
		Eater role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<Eater.EaterOption, bool>(Eater.EaterOption.CanUseVent));
		Assert.Equal(5, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Neutral/Eater.cs:383-391 AbilityCount cap set in RoleSpecificInit is overwritten by RoleAbilityInit()")]
	public void Initialize_CapsAbilityCountToHalfPlayerCount()
	{
		// Arrange
		Eater role = new();
		role.CreateRoleAllOption();
		role.CreateAbility();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "P2", Vector3.zero, false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "P3", Vector3.zero, false, false);
		var (p4, _) = RoleTestContext.CreatePlayerMock(4, "P4", Vector3.zero, false, false);
		var gData = this.context.SetupGameData(
			this.context.LocalPlayerInfoMock.Object, p2.Object.Data, p3.Object.Data, p4.Object.Data);
		gData.SetupGet(g => g.PlayerCount).Returns(4);

		// Act
		role.Initialize();

		// Assert
		ICountBehavior countBehavior = Assert.IsAssignableFrom<ICountBehavior>(role.Button!.Behavior);
		Assert.Equal(2, countBehavior.AbilityCount);
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Neutral/Eater.cs:369-370 killEatActiveCoolTimeReduceRate reads EaterOption.KillEatCoolTimePenalty instead of EaterOption.KillEatActiveCoolTimeReduceRate")]
	public void ResetOnMeetingEnd_WhenNotActivated_AppliesConfiguredKillEatActiveCoolTimeReduceRate()
	{
		// Arrange
		Eater role = new();
		role.CreateRoleAllOption();
		this.context.SetOptionSelection(role.Loader, Eater.EaterOption.KillEatCoolTimePenalty, 0);
		this.context.SetOptionSelection(role.Loader, Eater.EaterOption.KillEatActiveCoolTimeReduceRate, 50);
		role.CreateAbility();
		role.Initialize();
		var modeFactory = (GraphicAndActiveTimeSwitcher<Eater.EaterAbilityMode>)modeFactoryField.GetValue(role)!;
		float initialKillActiveTime = modeFactory.Get(Eater.EaterAbilityMode.Kill).Time;

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		float updatedKillActiveTime = modeFactory.Get(Eater.EaterAbilityMode.Kill).Time;
		Assert.Equal(initialKillActiveTime * 0.5f, updatedKillActiveTime, 3);
	}

	[Fact]
	public void IsAbilityUse_AndIsAbilityCheck_WhenUninitialized_ReturnFalse()
	{
		// Arrange
		Eater uninit = createInitializedEater(createAbility: false, resetCoolOnMeeting: false);

		// Act
		bool uninitUse = uninit.IsAbilityUse();
		bool uninitCheck = uninit.IsAbilityCheck();

		// Assert
		Assert.False(uninitUse);
		Assert.False(uninitCheck);
	}

	[Fact]
	public void IsAbilityUse_WhenNoTargetInRange_ReturnsFalse()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
		setDeadBodies();

		// Act
		bool noTargetUse = role.IsAbilityUse();

		// Assert
		Assert.False(noTargetUse);
	}

	[Fact]
	public void IsAbilityUse_WhenPlayerTargetInRange_ReturnsTrue()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);
		setDeadBodies();

		// Act
		bool playerTargetUse = role.IsAbilityUse();

		// Assert
		Assert.True(playerTargetUse);
	}

	[Fact]
	public void UseAbility_AndIsAbilityCheck_WhenPlayerTargetInRange_Succeed()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);
		setDeadBodies();
		role.IsAbilityUse();

		// Act
		bool playerUseResult = role.UseAbility();
		bool playerCheck = role.IsAbilityCheck();

		// Assert
		Assert.True(playerUseResult);
		Assert.True(playerCheck);
	}

	[Fact]
	public void IsAbilityUse_AndIsAbilityCheck_WhenDeadBodyInRange_ReturnTrue()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		Mock<NetworkedPlayerInfo> deadInfo = new(IntPtr.Zero);
		deadInfo.SetupGet(d => d.PlayerId).Returns((byte)3);
		deadInfo.SetupGet(d => d.IsDead).Returns(true);
		DeadBody body = createDeadBody(3, new Vector3(0.2f, 0f, 0f));
		Mock<Collider2D> colliderMock = new(IntPtr.Zero);
		colliderMock.Setup(c => c.CompareTag("DeadBody")).Returns(true);
		colliderMock.Setup(c => c.GetComponent<DeadBody>()).Returns(body);
		Mock<MockPhysics2DOverlapCircleAllHelper> overlapHelper = new();
		overlapHelper
			.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<float>(), It.IsAny<int>()))
			.Returns(new Il2CppReferenceArray<Collider2D>([colliderMock.Object]));
		MockPhysics2DOverlapCircleAllHelper.Instance = overlapHelper.Object;
		MockPhysicsHelpersAnythingBetweenHelper? prevAnything = MockPhysicsHelpersAnythingBetweenHelper.Instance;
		Mock<MockPhysicsHelpersAnythingBetweenHelper> anythingHelper = new();
		anythingHelper
			.Setup(h => h.Invoke(It.IsAny<Vector2>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<bool>()))
			.Returns(false);
		MockPhysicsHelpersAnythingBetweenHelper.Instance = anythingHelper.Object;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object);
		setDeadBodies(body);

		try
		{
			// Act
			bool deadBodyUse = role.IsAbilityUse();
			bool deadBodyCheck = role.IsAbilityCheck();

			// Assert
			Assert.True(deadBodyUse);
			Assert.True(deadBodyCheck);
		}
		finally
		{
			MockPhysicsHelpersAnythingBetweenHelper.Instance = prevAnything!;
		}
	}

	[Fact]
	public void UseAbility_WhenTargetIsInvincible_ReturnsFalse()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Shielded", new Vector3(0.1f, 0f, 0f), false, false);
		SpecialCrew targetRole = new();
		Mock<IAbility> abilityMock = new();
		Mock<IInvincible> invincible = abilityMock.As<IInvincible>();
		invincible.Setup(i => i.IsValidAbilitySource(It.IsAny<byte>())).Returns(true);
		invincible.Setup(i => i.IsBlockKillFrom(It.IsAny<byte?>())).Returns(true);
		typeof(SingleRoleBase)
			.GetField("<AbilityClass>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(targetRole, abilityMock.Object);
		ExtremeRoleManager.GameRole[2] = targetRole;
		this.context.SetAllPlayerControls(this.context.LocalPlayerMock.Object, p2.Object);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2.Object.Data);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		setDeadBodies();
		bool canUse = role.IsAbilityUse();
		Assert.True(canUse);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void CleanUp_WhenTargetDeadBodySet_SendsCleanDeadBodyRpc()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		var (_, p2Info) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		targetDeadBodyField.SetValue(role, p2Info.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal((byte)2, this.context.WrittenBytes[0]);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.CleanDeadBody,
				It.IsAny<Hazel.SendOption>(),
				It.IsAny<int>()),
			Times.Once);
	}

	[Fact]
	public void CleanUp_WhenTargetPlayerSet_SendsMurderAndDeadReasonRpcs()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "Live", Vector3.zero, false, false);
		targetPlayerField.SetValue(role, p3.Object);
		this.context.ResetRpcBuffers();

		// Act
		role.CleanUp();

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 2);
		Assert.Contains((byte)3, this.context.WrittenBytes);
		this.context.ClientMock.Verify(
			c => c.StartRpcImmediately(
				It.IsAny<uint>(),
				(byte)RPCOperator.Command.UncheckedMurderPlayer,
				It.IsAny<Hazel.SendOption>(),
				It.IsAny<int>()),
			Times.Once);
	}

	[Fact]
	public void ResetOnMeetingEnd_WhenResetCoolEnabled_ResetsButtonCooldownToDefault()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: true);
		float defaultCool = role.Loader.GetValue<RoleAbilityCommonOption, float>(RoleAbilityCommonOption.AbilityCoolTime);
		role.Button!.Behavior.SetCoolTime(99.0f);

		// Act
		role.ResetOnMeetingEnd(null);

		// Assert
		Assert.Equal(defaultCool, role.Button.Behavior.CoolTime, 3);
	}

	[Fact]
	public void Update_WhenAbilityCountZero_SetsIsWinAndSendsWinRpc()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		ICountBehavior countBehavior = (ICountBehavior)role.Button!.Behavior;
		countBehavior.SetAbilityCount(0);
		this.context.ResetRpcBuffers();

		// Act
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsWin);
		Assert.Equal(1, this.context.StartRpcCallCount);
	}

	[Fact]
	public void HookMurderPlayer_AddsArrowForVictim()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);
		DeadBody body = createDeadBody(3, new Vector3(1f, 2f, 0f));
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, killer.Object.Data, victimInfo.Object);
		setDeadBodies(body);
		FieldInfo arrowsField = typeof(Eater).GetField("deadBodyArrow", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		role.HookMurderPlayer(killer.Object, victim.Object);

		// Assert
		int countAfterHook = ((System.Collections.ICollection)arrowsField.GetValue(role)!).Count;
		Assert.Equal(1, countAfterHook);
	}

	[Fact]
	public void ResetOnMeetingStart_ClearsArrows()
	{
		// Arrange
		Eater role = createInitializedEater(createAbility: true, resetCoolOnMeeting: false);
		var (killer, _) = RoleTestContext.CreatePlayerMock(2, "Killer", Vector3.zero, false, false);
		var (victim, victimInfo) = RoleTestContext.CreatePlayerMock(3, "Victim", Vector3.zero, true, false);
		DeadBody body = createDeadBody(3, new Vector3(1f, 2f, 0f));
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, killer.Object.Data, victimInfo.Object);
		setDeadBodies(body);
		role.HookMurderPlayer(killer.Object, victim.Object);
		FieldInfo arrowsField = typeof(Eater).GetField("deadBodyArrow", BindingFlags.NonPublic | BindingFlags.Instance)!;

		// Act
		role.ResetOnMeetingStart();

		// Assert
		int countAfterReset = ((System.Collections.ICollection)arrowsField.GetValue(role)!).Count;
		Assert.Equal(0, countAfterReset);
	}

	[Fact]
	public void IsSameTeam_WhenSameControlId_ReturnsTrue()
	{
		// Arrange
		Eater self = createInitializedEater(createAbility: false, resetCoolOnMeeting: false);
		self.SetControlId(1);

		// Act
		bool same = self.IsSameTeam(self);

		// Assert
		Assert.True(same);
	}

	[Fact]
	public void IsSameTeam_WhenDifferentControlId_ReturnsFalse()
	{
		// Arrange
		Eater self = createInitializedEater(createAbility: false, resetCoolOnMeeting: false);
		self.SetControlId(1);
		Eater other = createInitializedEater(createAbility: false, resetCoolOnMeeting: false);
		other.SetControlId(2);

		// Act
		bool diff = self.IsSameTeam(other);

		// Assert
		Assert.False(diff);
	}

	private Eater createInitializedEater(bool createAbility, bool resetCoolOnMeeting)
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
