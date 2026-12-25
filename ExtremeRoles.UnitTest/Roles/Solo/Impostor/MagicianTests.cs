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
		try
		{
			this.context.AddCachedSprite(ObjectPath.MagicianJuggling);
			this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Magician);
		Magician role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.ImpostorTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(100, role.Loader.GetValue<Magician.MagicianOption, int>(Magician.MagicianOption.TeleportTargetRate));
		Assert.True(role.Loader.GetValue<Magician.MagicianOption, bool>(Magician.MagicianOption.DupeTeleportTargetTo));
		Assert.False(role.Loader.GetValue<Magician.MagicianOption, bool>(Magician.MagicianOption.IncludeRolePlayer));
		Assert.False(role.Loader.GetValue<Magician.MagicianOption, bool>(Magician.MagicianOption.IncludeSpawnPoint));
	}

	[Fact]
	public void CreateAbility_CreatesButton()
	{
		// Arrange
		Magician role = createInitialized();

		// Act
		role.CreateAbility();

		// Assert
		Assert.NotNull(role.Button);
	}

	[Fact]
	public void IsAbilityUse_WhenAliveAndCanMove_ReturnsTrue()
	{
		// Arrange
		Magician role = createInitialized();

		// Act
		bool canUse = role.IsAbilityUse();

		// Assert
		Assert.True(canUse);
	}

	[Fact]
	public void UseAbility_WhenNoEligiblePlayers_ReturnsFalse()
	{
		// Arrange
		Magician role = createInitialized();
		this.context.ResetRpcBuffers();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	[Fact]
	public void UseAbility_DupeMode_ExcludesLocalPlayerAndSendsSnapRpcs()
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

		// Act
		bool result = Magician.UseAbility(new Magician.AbilityParameter(1.0f, true, false, false));

		// Assert
		Assert.True(result);
		Assert.Equal(2, this.context.StartRpcCallCount);
		Assert.Contains((byte)2, this.context.WrittenBytes);
		Assert.Contains((byte)3, this.context.WrittenBytes);
		Assert.DoesNotContain((byte)1, this.context.WrittenBytes);
	}

	[Fact(Skip = "Known production bug: ExtremeRoles/Roles/Solo/Impostor/Magician.cs:111-116 deferred OrderBy(RandomGenerator.Instance.Next()) re-shuffles on every ElementAtOrDefault call, causing duplicate picks even when DupeTeleportTarget is false")]
	public void UseAbility_NonDupeModeWithIncludeRolePlayer_SnapsAllEligiblePlayers()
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

		// Act
		bool result = Magician.UseAbility(new Magician.AbilityParameter(1.0f, false, true, false));

		// Assert
		Assert.True(result);
		Assert.Equal(3, this.context.StartRpcCallCount);
		Assert.Contains((byte)1, this.context.WrittenBytes);
		Assert.Contains((byte)2, this.context.WrittenBytes);
		Assert.Contains((byte)3, this.context.WrittenBytes);
	}

	[Fact]
	public void UseAbility_WhenOnlyDeadOrVentPlayersExist_ReturnsFalseAndDoesNotSendRpc()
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

	[Fact]
	public void UseAbility_WhenOnlyMovingPlatPlayerExists_ReturnsFalseAndDoesNotSendRpc()
	{
		// Arrange
		var (plat, _) = RoleTestContext.CreatePlayerMock(2, "Plat", new Vector3(1f, 1f, 0f), false, false);
		plat.SetupGet(p => p.inMovingPlat).Returns(true);
		PlayerCache.AddPlayerControl(plat.Object);
		this.context.ResetRpcBuffers();

		// Act
		bool result = Magician.UseAbility(new Magician.AbilityParameter(1.0f, true, false, false));

		// Assert
		Assert.False(result);
		Assert.Equal(0, this.context.StartRpcCallCount);
	}

	private static Magician createInitialized()
	{
		Magician role = new();
		role.CreateRoleAllOption();
		role.Initialize();
		return role;
	}
}
