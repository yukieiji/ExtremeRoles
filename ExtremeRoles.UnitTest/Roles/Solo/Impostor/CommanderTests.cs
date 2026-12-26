using System;

using AmongUs.GameOptions;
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
	private readonly MockGameOptionsManagerget_InstanceHelper? previousGameOptionsHelper;

	public CommanderTests()
	{
		this.previousGameOptionsHelper = MockGameOptionsManagerget_InstanceHelper.Instance;
		this.context = new RoleTestContext();
		try
		{
			this.context.AddCachedSprite(ObjectPath.CommanderAttackCommand);
			this.context.AddCachedAudio(Sound.Type.CommanderReduceKillCool);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		MockGameOptionsManagerget_InstanceHelper.Instance = this.previousGameOptionsHelper!;
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Commander);
		Commander role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(2.0f, role.Loader.GetValue<Commander.CommanderOption, float>(Commander.CommanderOption.KillCoolReduceTime), 2);
		Assert.Equal(1.5f, role.Loader.GetValue<Commander.CommanderOption, float>(Commander.CommanderOption.KillCoolReduceImpBonus), 2);
		Assert.Equal(2, role.Loader.GetValue<Commander.CommanderOption, int>(Commander.CommanderOption.IncreaseKillNum));
	}

	[Fact]
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		Commander role = createInitializedCommander();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenAliveAndCanMove_ReturnsTrue()
	{
		// Arrange
		Commander role = createInitializedCommander();
		role.CreateAbility();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenLocalPlayerIsImpostor_SendsRpcAndReducesKillTimer()
	{
		// Arrange
		setNumImpostors(1);
		Commander role = createInitializedCommander();
		ExtremeRoleManager.GameRole[1] = role;
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;
		this.context.ResetRpcBuffers();

		// Act
		bool used = role.UseAbility();

		// Assert
		byte[] expectedBytes = [(byte)1];
		Assert.True(used);
		Assert.Equal(18.0f, this.context.LocalPlayerMock.Object.killTimer, 2);
		Assert.Equal(1, this.context.StartRpcCallCount);
		Assert.Equal(expectedBytes, this.context.WrittenBytes);
	}

	[Fact]
	public void AttackCommad_WhenDeadImpostorExists_AppliesImpBonusReduction()
	{
		// Arrange
		setNumImpostors(2);
		Commander role = createInitializedCommander();
		ExtremeRoleManager.GameRole[1] = role;
		ExtremeRoleManager.GameRole[2] = new Commander();
		var (_, deadImpInfo) = RoleTestContext.CreatePlayerMock(2, "DeadImp", Vector3.zero, true, false);
		this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object, deadImpInfo.Object);
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;

		// Act
		Commander.AttackCommad(1);

		// Assert
		Assert.Equal(16.5f, this.context.LocalPlayerMock.Object.killTimer, 2);
	}

	[Fact]
	public void AttackCommad_WhenLocalPlayerIsCrew_DoesNotReduceKillTimer()
	{
		// Arrange
		Commander role = createInitializedCommander();
		ExtremeRoleManager.GameRole[1] = new SpecialCrew();
		ExtremeRoleManager.GameRole[2] = role;
		this.context.LocalPlayerMock.Object.killTimer = 20.0f;

		// Act
		Commander.AttackCommad(2);

		// Assert
		Assert.Equal(20.0f, this.context.LocalPlayerMock.Object.killTimer, 2);
	}

	[Fact]
	public void TryRolePlayerKillTo_FirstKill_DoesNotIncreaseAbilityCount()
	{
		// Arrange
		Commander role = createInitializedCommander();
		role.CreateAbility();
		ICountBehavior count = (ICountBehavior)role.Button.Behavior;
		int initialCount = count.AbilityCount;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(initialCount, count.AbilityCount);
	}

	[Fact]
	public void TryRolePlayerKillTo_SecondKill_IncreasesAbilityCountByOne()
	{
		// Arrange
		Commander role = createInitializedCommander();
		role.CreateAbility();
		ICountBehavior count = (ICountBehavior)role.Button.Behavior;
		int initialCount = count.AbilityCount;
		var (victim, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Act
		bool result = role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, victim.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(initialCount + 1, count.AbilityCount);
	}

	private static void setNumImpostors(int numImpostors)
	{
		Mock<IGameOptions> optsMock = new(IntPtr.Zero);
		optsMock.Setup(o => o.GetInt(Int32OptionNames.NumImpostors)).Returns(numImpostors);
		Mock<GameOptionsManager> mgrMock = new(IntPtr.Zero);
		mgrMock.SetupGet(m => m.CurrentGameOptions).Returns(optsMock.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> helper = new();
		helper.Setup(h => h.Invoke()).Returns(mgrMock.Object);
		MockGameOptionsManagerget_InstanceHelper.Instance = helper.Object;
	}

	private static Commander createInitializedCommander()
	{
		Commander role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
