using System;

using Xunit;

using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Solo.Host;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class XionTests : IDisposable
{
	private readonly RoleTestContext context;
	private readonly byte previousPlayerId;

	public XionTests()
	{
		this.previousPlayerId = Xion.PlayerId;
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		Xion.PlayerId = this.previousPlayerId;
		this.context.Dispose();
	}

	[Fact]
	public void SpeedOperations_UpdateAndResetPlayerSpeedSystem()
	{
		// Arrange
		Xion xion = new(1);
		PlayerSpeedSystem speedSystem = PlayerSpeedSystem.Get();

		// Act
		xion.speedUp();
		bool hasAfterUp = speedSystem.TryGetSpeed(1, out float afterUp);
		xion.speedDown();
		bool hasAfterDown = speedSystem.TryGetSpeed(1, out float afterDown);
		xion.resetSpeed();
		bool hasAfterReset = speedSystem.TryGetSpeed(1, out float afterReset);

		// Assert
		Assert.Equal((byte)1, Xion.PlayerId);
		Assert.Equal(ExtremeRoleId.Xion, xion.Core.Id);
		Assert.True(hasAfterUp);
		Assert.Equal(1.25f, afterUp, 2);
		Assert.True(hasAfterDown);
		Assert.True(afterDown < afterUp);
		Assert.False(hasAfterReset);
		Assert.Equal(0.0f, afterReset);
	}
}
