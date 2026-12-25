using System;

using Moq;
using Xunit;

using ExtremeRoles.Module.CustomOption;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Solo.Neutral;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Neutral;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class JesterTests : IDisposable
{
	private readonly RoleTestContext context;

	public JesterTests()
	{
		this.context = new RoleTestContext();
		this.context.AddCachedSprite(ObjectPath.JesterOutburst);
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void CreateRoleAllOption_CreatesExpectedDefaultOptions()
	{
		// Arrange
		int groupId = ExtremeRoleManager.GetRoleGroupId(ExtremeRoleId.Jester);
		Jester role = new();

		// Act
		role.CreateRoleAllOption();

		// Assert
		bool exists = OptionManager.Instance.TryGetCategory(OptionTab.NeutralTab, groupId, out var category);
		Assert.True(exists);
		Assert.NotNull(category);
		Assert.Equal(1.0f, role.Loader.GetValue<Jester.JesterOption, float>(Jester.JesterOption.OutburstDistance), 2);
		Assert.True(role.Loader.GetValue<Jester.JesterOption, bool>(Jester.JesterOption.UseSabotage));
		Assert.Equal(5, role.Loader.GetValue<RoleAbilityCommonOption, int>(RoleAbilityCommonOption.AbilityCount));
	}

	[Fact]
	public void ExiledAction_SetsIsWinTrue()
	{
		// Arrange
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Jester role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		role.ExiledAction(this.context.LocalPlayerMock.Object);

		// Assert
		Assert.True(role.IsWin);
	}

	[Fact]
	public void IsAbilityUse_WhenNoNearbyPlayers_ReturnsFalse()
	{
		// Arrange
		this.context.SetShipStatus(new Mock<ShipStatus>(IntPtr.Zero).Object);
		Jester role = new();
		role.CreateRoleAllOption();
		role.Initialize();

		// Act
		bool result = role.IsAbilityUse();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void OutburstKill_WhenTargetNotLocalPlayer_DoesNotSendRpc()
	{
		// Arrange
		this.context.ResetRpcBuffers();

		// Act
		Jester.OutburstKill(2, 3);

		// Assert
		Assert.Equal(0, this.context.StartRpcCallCount);
	}
}
