using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class CommanderTests : IDisposable
{
	private readonly RoleTestContext context;

	public CommanderTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.CommanderAttackCommand);
		this.context.AddCachedAudio(Sound.Type.CommanderReduceKillCool);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Commander);
		Commander role = createInitializedCommander();

		// Act
		role.CreateAbility();
		bool canUse = role.IsAbilityUse();
		role.ResetOnMeetingStart();
		role.ResetOnMeetingEnd(null);

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.NotNull(role.Button);
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_ReducesLocalImpostorKillTimer_AndSkipsNonImpostor()
	{
		// Arrange
		Commander role = createInitializedCommander();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		this.context.ResetRpcBuffers();

		// Act - impostor reduces killTimer & sends RPC
		bool used = role.UseAbility();
		float timerAfter = this.context.LocalPlayerMock.Object.killTimer;

		// Act - non-impostor skips reduction
		ExtremeRoleManager.GameRole[1] = new SpecialCrew();
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		Commander.AttackCommad(1);
		float crewTimerAfter = this.context.LocalPlayerMock.Object.killTimer;

		// Assert
		Assert.True(used);
		Assert.True(timerAfter < 20.0f);
		Assert.Equal(20.0f, crewTimerAfter, 2);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void TryRolePlayerKillTo_IncreasesAbilityCountEveryConfiguredKills()
	{
		// Arrange
		Commander role = createInitializedCommander();
		role.CreateAbility();
		ICountBehavior count = Assert.IsAssignableFrom<ICountBehavior>(role.Button.Behavior);
		int initialCount = count.AbilityCount;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		int countAfter1 = count.AbilityCount;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);
		int countAfter2 = count.AbilityCount;

		// Assert
		Assert.Equal(initialCount, countAfter1);
		Assert.Equal(initialCount + 1, countAfter2);
	}

	private static Commander createInitializedCommander()
	{
		Commander role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
