using System;

using AmongUs.GameOptions;
using Xunit;

using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Combination.Broker;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Broker;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BrokerManagerTests : IDisposable
{
	private readonly RoleTestContext context;

	public BrokerManagerTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_RegistersAllBrokerOptionsWithoutImpostorAssignToggle()
	{
		// Arrange
		BrokerManager manager = new();

		// Act
		manager.CreateRoleAllOption();
		ExtremeRoleId roleId = manager.BaseRole.Core.Id;
		int minAssigns = manager.Loader.GetValue<CombinationRoleCommonOption, int>(
			CombinationRoleCommonOption.AssignsNum);
		bool hasIsAssignImposter = manager.Loader.TryGet(
			CombinationRoleCommonOption.IsAssignImposter,
			out _);
		float abilityCool = manager.Loader.GetValue<RoleAbilityCommonOption, float>(
			RoleAbilityCommonOption.AbilityCoolTime);
		int abilityCount = manager.Loader.GetValue<RoleAbilityCommonOption, int>(
			RoleAbilityCommonOption.AbilityCount);
		float wantedRange = manager.Loader.GetValue<BrokerRole.Option, float>(
			BrokerRole.Option.WantedRange);
		bool isExcludeFakeImpostor = manager.Loader.GetValue<BrokerRole.Option, bool>(
			BrokerRole.Option.IsExcludeFakeImpostor);
		float killCoolReduce = manager.Loader.GetValue<BrokerRole.Option, float>(
			BrokerRole.Option.KillCoolReduceTime);
		float abilityCoolReduce = manager.Loader.GetValue<BrokerRole.Option, float>(
			BrokerRole.Option.AbilityCoolReduceTime);
		int addAbilityCount = manager.Loader.GetValue<BrokerRole.Option, int>(
			BrokerRole.Option.AddAbilityCount);
		bool isShowArrow = manager.Loader.GetValue<BrokerRole.Option, bool>(
			BrokerRole.Option.IsShowArrow);
		float arrowUpdateCycle = manager.Loader.GetValue<BrokerRole.Option, float>(
			BrokerRole.Option.ArrowUpdateCycle);

		// Assert
		Assert.Equal(ExtremeRoleId.Broker, roleId);
		Assert.Equal(2, minAssigns);
		Assert.False(hasIsAssignImposter);
		Assert.Equal(IRoleAbility.DefaultCoolTime, abilityCool);
		Assert.Equal(3, abilityCount);
		Assert.Equal(1.5f, wantedRange);
		Assert.True(isExcludeFakeImpostor);
		Assert.Equal(5.0f, killCoolReduce);
		Assert.Equal(5.0f, abilityCoolReduce);
		Assert.Equal(0, addAbilityCount);
		Assert.False(isShowArrow);
		Assert.Equal(10.0f, arrowUpdateCycle);
	}

	[Fact]
	public void GetRole_WithBrokerIdAndImpostorRoleType_ReturnsClone()
	{
		// Arrange
		BrokerManager manager = new();
		manager.CreateRoleAllOption();

		// Act
		MultiAssignRoleBase? result = manager.GetRole(
			(int)ExtremeRoleId.Broker,
			RoleTypes.Impostor);

		// Assert
		Assert.NotNull(result);
		Assert.IsType<BrokerRole>(result);
		Assert.NotSame(manager.BaseRole, result);
		Assert.Equal(ExtremeRoleType.Impostor, result.Core.Team);
	}

	[Fact]
	public void GetRole_WithDifferentRoleId_ReturnsNull()
	{
		// Arrange
		BrokerManager manager = new();
		manager.CreateRoleAllOption();

		// Act
		MultiAssignRoleBase? result = manager.GetRole(
			(int)ExtremeRoleId.Sharer,
			RoleTypes.Impostor);

		// Assert
		Assert.Null(result);
	}
}
