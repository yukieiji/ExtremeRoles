using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using BepInEx.Unity.IL2CPP.Utils;
using MonoMod.RuntimeDetour;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface.Ability;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral.Missionary;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MissionaryTests : IDisposable
{
	private static readonly FieldInfo timerField = typeof(MissionaryRole)
		.GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private static readonly FieldInfo lambField = typeof(MissionaryRole)
		.GetField("lamb", BindingFlags.NonPublic | BindingFlags.Instance)!;

	private delegate Coroutine StartCoroutineOrig(MonoBehaviour self, IEnumerator routine);
	private delegate Coroutine StartCoroutineHook(StartCoroutineOrig orig, MonoBehaviour self, IEnumerator routine);

	private readonly RoleTestContext context;

	public MissionaryTests()
	{
		this.context = new RoleTestContext();
		this.context.EnsureShipState();
		this.context.AddCachedSprite(ObjectPath.MissionaryPropagate);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Missionary);
		MissionaryRole role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.True(role.Loader.GetValue<MissionaryRole.MissionaryOption, bool>(MissionaryRole.MissionaryOption.TellDeparture));
		Assert.Equal(1.2f, role.Loader.GetValue<MissionaryRole.MissionaryOption, float>(MissionaryRole.MissionaryOption.PropagateRange), 2);
		Assert.False(role.Loader.GetValue<MissionaryRole.MissionaryOption, bool>(MissionaryRole.MissionaryOption.IsUseSolemnJudgment));
	}

	[Fact]
	public void RoleSpecificInit_AndCreateAbility_InitializeStatusHandlerAndButton()
	{
		// Arrange
		MissionaryRole role = new();
		role.CreateRoleAllOption();

		// Act
		role.Initialize();
		role.CreateAbility();

		// Assert
		Assert.IsType<MissionaryStatus>(role.Status);
		Assert.IsType<MissionaryAbility>(role.AbilityClass);
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_AndUseAbility_PropagateAndPreventDuplicateTarget()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		var (p2, p2Info) = RoleTestContext.CreatePlayerMock(2, "Target", new Vector3(0.2f, 0f, 0f), false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, p2Info.Object);

		// Act
		bool canUseFirst = role.IsAbilityUse();
		bool used = role.UseAbility();
		bool canUseAgain = role.IsAbilityUse();
		string tag = role.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.True(canUseFirst);
		Assert.True(used);
		Assert.False(canUseAgain);
		Assert.Contains("×", tag);
	}

	[Fact]
	public void UseAbility_WhenJudgementTarget_KillsImmediatelyAndRemovesMark()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		MissionaryStatus status = Assert.IsType<MissionaryStatus>(role.Status);
		status.AddJudgementTarget(2);
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Judged", Vector3.zero, false, false);
		ExtremeRoleManager.GameRole[2] = new SpecialCrew();
		role.targetPlayer = p2.Object;
		string tagBefore = role.GetRolePlayerNameTag(new SpecialCrew(), 2);
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();
		string tagAfter = role.GetRolePlayerNameTag(new SpecialCrew(), 2);

		// Assert
		Assert.Contains("★", tagBefore);
		Assert.True(used);
		Assert.True(this.context.StartRpcCallCount >= 1);
		Assert.Equal(string.Empty, tagAfter);
	}

	[Fact]
	public void UseAbility_WhenTargetNullOrInvincible_ReturnsFalse()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		bool nullResult = role.UseAbility();

		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Shielded", Vector3.zero, false, false);
		SpecialCrew targetRole = new();
		Mock<IAbility> abilityMock = new();
		abilityMock.As<IInvincible>().Setup(i => i.IsBlockKillFrom(It.IsAny<byte?>())).Returns(true);
		typeof(SingleRoleBase)
			.GetField("<AbilityClass>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(targetRole, abilityMock.Object);
		ExtremeRoleManager.GameRole[2] = targetRole;
		role.targetPlayer = p2.Object;

		// Act
		bool invincibleResult = role.UseAbility();

		// Assert
		Assert.False(nullResult);
		Assert.False(invincibleResult);
	}

	[Fact]
	public void Update_WhenTimerExpires_TriggersDepartureRpcAndCoroutine()
	{
		// Arrange
		MissionaryRole role = createInitializedMissionary();
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "Lamb", Vector3.zero, false, false);
		List<PlayerControl> lamb = (List<PlayerControl>)lambField.GetValue(role)!;
		lamb.Add(p2.Object);
		timerField.SetValue(role, 0.0f);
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
		role.Update(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(this.context.StartRpcCallCount >= 2);
		Assert.Equal(1, coroutineCalls);
	}

	[Fact]
	public void ResetOnMeetingStartAndEnd_ClearDeadJudgementTargets_AndIsSameTeamWorks()
	{
		// Arrange
		MissionaryRole self = createInitializedMissionary();
		self.SetControlId(1);
		MissionaryRole other = createInitializedMissionary();
		other.SetControlId(2);
		MissionaryStatus status = Assert.IsType<MissionaryStatus>(self.Status);
		status.AddJudgementTarget(2);
		status.AddJudgementTarget(3);
		var (_, deadInfo) = RoleTestContext.CreatePlayerMock(2, "Dead", Vector3.zero, true, false);
		var (_, exiledInfo) = RoleTestContext.CreatePlayerMock(3, "Exiled", Vector3.zero, false, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadInfo.Object, exiledInfo.Object);

		// Act
		self.ResetOnMeetingStart();
		bool deadRemoved = !status.ContainsJudgementTarget(2);
		self.ResetOnMeetingEnd(exiledInfo.Object);
		bool exiledRemoved = !status.ContainsJudgementTarget(3);

		// Assert
		Assert.True(deadRemoved);
		Assert.True(exiledRemoved);
		Assert.True(self.IsSameTeam(self));
		Assert.False(self.IsSameTeam(other));
	}

	private static MissionaryRole createInitializedMissionary()
	{
		MissionaryRole role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
