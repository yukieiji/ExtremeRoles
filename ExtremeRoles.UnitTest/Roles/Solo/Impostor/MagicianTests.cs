using System;

using Moq;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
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
		Assert.Equal(1, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
		Assert.Equal(100, role.Loader.GetValue<Magician.MagicianOption, int>(Magician.MagicianOption.TeleportTargetRate));
		Assert.True(role.Loader.GetValue<Magician.MagicianOption, bool>(Magician.MagicianOption.DupeTeleportTargetTo));
		Assert.False(role.Loader.GetValue<Magician.MagicianOption, bool>(Magician.MagicianOption.IncludeSpawnPoint));
		Assert.False(role.Loader.GetValue<Magician.MagicianOption, bool>(Magician.MagicianOption.IncludeRolePlayer));
	}

	[Fact]
	public void UseAbility_WhenNoValidPlayers_ReturnsFalse()
	{
		// Arrange
		Magician.AbilityParameter param = new(1.0f, true, false, false);

		// Act
		bool result = Magician.UseAbility(param);

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenValidPlayersExistAndDupeTrue_SnapsPlayersAndReturnsTrue()
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "P2", new Vector3(1.0f, 1.0f, 0f), false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "P3", new Vector3(5.0f, 5.0f, 0f), false, false);
		p2.SetupGet(p => p.NetTransform).Returns(new Mock<CustomNetworkTransform>(IntPtr.Zero).Object);
		p3.SetupGet(p => p.NetTransform).Returns(new Mock<CustomNetworkTransform>(IntPtr.Zero).Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p3.Object);
		Magician.AbilityParameter param = new(1.0f, true, false, false);
		this.context.ResetRpcBuffers();

		// Act
		bool result = Magician.UseAbility(param);

		// Assert
		Assert.True(result);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}

	[Fact]
	public void UseAbility_WhenValidPlayersExistAndDupeFalse_SnapsPlayersWithoutDupeAndReturnsTrue()
	{
		// Arrange
		var (p2, _) = RoleTestContext.CreatePlayerMock(2, "P2", new Vector3(1.0f, 1.0f, 0f), false, false);
		var (p3, _) = RoleTestContext.CreatePlayerMock(3, "P3", new Vector3(5.0f, 5.0f, 0f), false, false);
		p2.SetupGet(p => p.NetTransform).Returns(new Mock<CustomNetworkTransform>(IntPtr.Zero).Object);
		p3.SetupGet(p => p.NetTransform).Returns(new Mock<CustomNetworkTransform>(IntPtr.Zero).Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p2.Object);
		ExtremeRoles.Performance.PlayerCache.AddPlayerControl(p3.Object);
		Magician.AbilityParameter param = new(1.0f, false, false, false);
		this.context.ResetRpcBuffers();

		// Act
		bool result = Magician.UseAbility(param);

		// Assert
		Assert.True(result);
		Assert.True(this.context.StartRpcCallCount >= 1);
	}
}
