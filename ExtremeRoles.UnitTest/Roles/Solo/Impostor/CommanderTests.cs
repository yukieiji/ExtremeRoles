using System;
using System.Reflection;

using AmongUs.GameOptions;
using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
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
		this.context.AddCachedAudio(ExtremeRoles.Helper.Sound.Type.CommanderReduceKillCool);
	}

	public void Dispose()
	{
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
		Assert.Equal(2.0f, role.Loader.GetValue<Commander.CommanderOption, float>(Commander.CommanderOption.KillCoolReduceTime));
		Assert.Equal(1.5f, role.Loader.GetValue<Commander.CommanderOption, float>(Commander.CommanderOption.KillCoolReduceImpBonus));
		Assert.Equal(2, role.Loader.GetValue<Commander.CommanderOption, int>(Commander.CommanderOption.IncreaseKillNum));
		Assert.Equal(1, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
	}

	[Fact]
	public void CreateAbility_CreatesCountButton()
	{
		// Arrange
		Commander role = createInitialized();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
		CountBehavior behavior = Assert.IsType<CountBehavior>(role.Button!.Behavior);
		Assert.Equal(1, behavior.AbilityCount);
	}

	[Fact]
	public void UseAbility_SendsRpcAndReducesImpostorKillTimer()
	{
		// Arrange
		Mock<IGameOptions> optsMock = new(IntPtr.Zero);
		optsMock.Setup(o => o.GetInt(Int32OptionNames.NumImpostors)).Returns(2);
		Mock<GameOptionsManager> mgrMock = new(IntPtr.Zero);
		mgrMock.SetupGet(m => m.CurrentGameOptions).Returns(optsMock.Object);
		Mock<MockGameOptionsManagerget_InstanceHelper> mgrHelper = new();
		mgrHelper.Setup(h => h.Invoke()).Returns(mgrMock.Object);
		MockGameOptionsManagerget_InstanceHelper? previous = MockGameOptionsManagerget_InstanceHelper.Instance;
		MockGameOptionsManagerget_InstanceHelper.Instance = mgrHelper.Object;

		try
		{
			Commander role = createInitialized();
			ExtremeRoleManager.GameRole[1] = role;
			this.context.LocalPlayerMock.Object.killTimer = 20.0f;
			this.context.SetupGameData(this.context.LocalPlayerInfoMock.Object);
			this.context.ResetRpcBuffers();

			// Act
			bool result = role.UseAbility();

			// Assert
			Assert.True(result);
			Assert.Equal(1, this.context.StartRpcCallCount);
			// 20 - 2.0 (base) - 1.5 * 1 (1 dead impostor) = 16.5
			Assert.Equal(16.5f, this.context.LocalPlayerMock.Object.killTimer, 2);
		}
		finally
		{
			MockGameOptionsManagerget_InstanceHelper.Instance = previous!;
		}
	}

	[Fact]
	public void TryRolePlayerKillTo_IncreasesAbilityCountOnConfiguredKillInterval()
	{
		// Arrange
		Commander role = createInitialized();
		role.CreateAbility();
		CountBehavior behavior = Assert.IsType<CountBehavior>(role.Button!.Behavior);
		var (targetMock, _) = RoleTestContext.CreatePlayerMock(2, "Victim", Vector3.zero, false, false);

		// Act
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);
		int countAfterOneKill = behavior.AbilityCount;
		role.TryRolePlayerKillTo(this.context.LocalPlayerMock.Object, targetMock.Object);
		int countAfterTwoKills = behavior.AbilityCount;

		// Assert
		Assert.Equal(1, countAfterOneKill);
		Assert.Equal(2, countAfterTwoKills);
	}

	private Commander createInitialized()
	{
		Commander role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
