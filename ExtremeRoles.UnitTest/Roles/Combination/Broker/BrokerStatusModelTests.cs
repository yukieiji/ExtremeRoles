using System;
using System.Collections.Generic;

using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination.Broker;
using ExtremeRoles.Roles.Solo.Crewmate;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Broker;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class BrokerStatusModelTests : IDisposable
{
	private readonly List<KeyValuePair<byte, SingleRoleBase>> savedGameRoles = [];

	public BrokerStatusModelTests()
	{
		foreach (var entry in ExtremeRoleManager.GameRole)
		{
			this.savedGameRoles.Add(entry);
		}
		ExtremeRoleManager.GameRole.Clear();
	}

	public void Dispose()
	{
		ExtremeRoleManager.GameRole.Clear();
		foreach (var (playerId, role) in this.savedGameRoles)
		{
			ExtremeRoleManager.GameRole[playerId] = role;
		}
	}

	private static BrokerConfig createDefaultConfig()
	{
		return new BrokerConfig(
			WantedRange: 2.0f,
			IsExcludeFakeImpostor: true,
			KillCoolReduceTime: 5.0f,
			AbilityCoolReduceTime: 4.0f,
			AddAbilityCount: 1,
			IsShowArrow: true,
			ArrowUpdateCycle: 5.0f);
	}

	private static BrokerRole createBrokerRole(int gameControlId)
	{
		BrokerRole role = new();
		role.SetControlId(gameControlId);
		return role;
	}

	[Fact]
	public void TryGetCurrentTarget_WhenTargetSet_ReturnsTarget()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(7, 4, 2);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		bool found = status.TryGetCurrentTarget(7, out BrokerSystem.WantedTarget target);

		// Assert
		Assert.True(found);
		Assert.Equal((byte)4, target.TargetPlayerId);
		Assert.Equal((byte)2, target.AssignerPlayerId);
	}

	[Theory]
	[InlineData(7, 4, true)]
	[InlineData(7, 9, false)]
	[InlineData(8, 4, false)]
	public void IsCurrentTarget_ReturnsExpectedResult(int queryControlId, byte queryPlayerId, bool expected)
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(7, 4, 2);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		bool result = status.IsCurrentTarget(queryControlId, queryPlayerId);

		// Assert
		Assert.Equal(expected, result);
	}

	[Fact]
	public void ClearCurrentTarget_RemovesTargetFromSystem()
	{
		// Arrange
		BrokerSystem system = new();
		system.SetTarget(7, 4, 2);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		status.ClearCurrentTarget(7);
		bool found = system.TryGetTarget(7, out _);

		// Assert
		Assert.False(found);
	}

	[Fact]
	public void IsPartnerKillBonusTarget_ReturnsFalse_WhenNoTargetSet()
	{
		// Arrange
		ExtremeRoleManager.GameRole[2] = createBrokerRole(1);
		BrokerSystem system = new();
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		bool result = status.IsPartnerKillBonusTarget(1, 2, 3);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsPartnerKillBonusTarget_ReturnsFalse_WhenKilledPlayerIsNotTarget()
	{
		// Arrange
		ExtremeRoleManager.GameRole[11] = createBrokerRole(1);
		BrokerSystem system = new();
		system.SetTarget(1, 5, 10);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		bool result = status.IsPartnerKillBonusTarget(1, 11, 6);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsPartnerKillBonusTarget_ReturnsFalse_WhenKillerIsAssigner()
	{
		// Arrange
		ExtremeRoleManager.GameRole[10] = createBrokerRole(1);
		BrokerSystem system = new();
		system.SetTarget(1, 5, 10);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		bool result = status.IsPartnerKillBonusTarget(1, 10, 5);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsPartnerKillBonusTarget_ReturnsFalse_WhenKillerIsNotBroker()
	{
		// Arrange
		ExtremeRoleManager.GameRole[11] = new SpecialCrew();
		BrokerSystem system = new();
		system.SetTarget(1, 5, 10);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		bool result = status.IsPartnerKillBonusTarget(1, 11, 5);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsPartnerKillBonusTarget_ReturnsFalse_WhenKillerIsOtherGroupBroker()
	{
		// Arrange
		ExtremeRoleManager.GameRole[11] = createBrokerRole(2);
		BrokerSystem system = new();
		system.SetTarget(1, 5, 10);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		bool result = status.IsPartnerKillBonusTarget(1, 11, 5);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void IsPartnerKillBonusTarget_ReturnsTrue_WhenSameGroupPartnerKillsTarget()
	{
		// Arrange
		ExtremeRoleManager.GameRole[11] = createBrokerRole(1);
		BrokerSystem system = new();
		system.SetTarget(1, 5, 10);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		bool result = status.IsPartnerKillBonusTarget(1, 11, 5);

		// Assert
		Assert.True(result);
	}

	[Fact]
	public void RequestSetTarget_SendsRpcAndSetsTargetOnHost()
	{
		// Arrange
		using RoleTestContext context = new();
		context.ClientMock.SetupGet(c => c.AmHost).Returns(true);
		ExtremeRoleManager.GameRole[1] = createBrokerRole(3);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		status.RequestSetTarget(3, 6);
		bool found = system.TryGetTarget(3, out BrokerSystem.WantedTarget target);
		byte[] bytes = [.. context.LastSentSystemBytes];

		// Assert
		Assert.True(found);
		Assert.Equal((byte)6, target.TargetPlayerId);
		Assert.Equal([(byte)ExtremeSystemType.BrokerSystem, (byte)BrokerSystem.Ops.SetTarget, (byte)6], bytes);
	}

	[Fact]
	public void RequestClearTarget_SendsRpcAndClearsLocalTarget()
	{
		// Arrange
		using RoleTestContext context = new();
		context.ClientMock.SetupGet(c => c.AmHost).Returns(false);
		ExtremeRoleManager.GameRole[1] = createBrokerRole(3);
		BrokerSystem system = BrokerSystem.GetOrRegister();
		system.SetTarget(3, 6, 2);
		BrokerStatusModel status = new(createDefaultConfig(), system);

		// Act
		status.RequestClearTarget(3);
		bool found = system.TryGetTarget(3, out _);
		byte[] bytes = [.. context.LastSentSystemBytes];

		// Assert
		Assert.False(found);
		Assert.Equal([(byte)ExtremeSystemType.BrokerSystem, (byte)BrokerSystem.Ops.ClearTarget], bytes);
	}
}
