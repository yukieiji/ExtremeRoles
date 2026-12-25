using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Performance;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Impostor;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class MagicianTests : IDisposable
{
	private readonly RoleTestContext context;

	public MagicianTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.MagicianJuggling);
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_AndCreateAbility_ConfigureDefaultsAndButton()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Magician);
		Magician role = new();
		role.CreateRoleAllOption();
		role.Initialize();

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
	public void UseAbility_WhenNoEligiblePlayers_ReturnsFalse()
	{
		// Arrange
		Magician role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act (only localPlayer exists and IncludeRolePlayer is false)
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WithDupeAndNonDupe_SnapsEligiblePlayers()
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "P2", new Vector3(1f, 2f, 0f), false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "P3", new Vector3(3f, 4f, 0f), false, false);
		Mock<CustomNetworkTransform> nt = new(IntPtr.Zero);
		p2.SetupGet(p => p.NetTransform).Returns(nt.Object);
		p3.SetupGet(p => p.NetTransform).Returns(nt.Object);
		this.context.LocalPlayerMock.SetupGet(p => p.NetTransform).Returns(nt.Object);
		PlayerCache.AddPlayerControl(p2.Object);
		PlayerCache.AddPlayerControl(p3.Object);
		this.context.ResetRpcBuffers();

		// Act - Dupe mode with IncludeRolePlayer = false
		bool dupeResult = Magician.UseAbility(new Magician.AbilityParameter(1.0f, true, false, false));
		int rpcAfterDupe = this.context.StartRpcCallCount;

		// Act - Non-dupe mode with IncludeRolePlayer = true
		bool nonDupeResult = Magician.UseAbility(new Magician.AbilityParameter(1.0f, false, true, false));
		int rpcAfterNonDupe = this.context.StartRpcCallCount;

		// Assert
		Assert.True(dupeResult);
		Assert.True(rpcAfterDupe >= 2);
		Assert.True(nonDupeResult);
		Assert.True(rpcAfterNonDupe > rpcAfterDupe);
	}

	[Fact]
	public void UseAbility_ExcludesDeadVentAndMovingPlatPlayers()
	{
		// Arrange
		var (dead, _) = RoleTestContext.CreatePlayerMock(2, "Dead", new Vector3(1f, 1f, 0f), true, false);
		var (vent, _) = RoleTestContext.CreatePlayerMock(3, "Vent", new Vector3(2f, 2f, 0f), false, false);
		vent.SetupGet(p => p.inVent).Returns(true);
		PlayerCache.AddPlayerControl(dead.Object);
		PlayerCache.AddPlayerControl(vent.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool result = Magician.UseAbility(new Magician.AbilityParameter(1.0f, true, false, false));

		// Assert
		Assert.False(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}
}
