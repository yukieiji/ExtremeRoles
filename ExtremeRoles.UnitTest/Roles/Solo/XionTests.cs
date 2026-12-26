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
	public void SpeedUp_WhenUnregistered_SetsSpeedTo125Percent()
	{
		// Arrange
		Xion xion = new(1);
		PlayerSpeedSystem speedSystem = PlayerSpeedSystem.Get();

		// Act
		xion.speedUp();
		bool hasSpeed = speedSystem.TryGetSpeed(1, out float speed);

		// Assert
		Assert.Equal((byte)1, Xion.PlayerId);
		Assert.Equal(ExtremeRoleId.Xion, xion.Core.Id);
		Assert.True(hasSpeed);
		Assert.Equal(1.25f, speed, 4);
	}

	[Fact]
	public void SpeedDown_WhenUnregistered_SetsSpeedTo75Percent()
	{
		// Arrange
		Xion xion = new(1);
		PlayerSpeedSystem speedSystem = PlayerSpeedSystem.Get();

		// Act
		xion.speedDown();
		bool hasSpeed = speedSystem.TryGetSpeed(1, out float speed);

		// Assert
		Assert.True(hasSpeed);
		Assert.Equal(0.75f, speed, 4);
	}

	[Fact]
	public void SpeedDown_AfterSpeedUp_MultipliesBy75Percent()
	{
		// Arrange
		Xion xion = new(1);
		PlayerSpeedSystem speedSystem = PlayerSpeedSystem.Get();
		xion.speedUp();

		// Act
		xion.speedDown();
		bool hasSpeed = speedSystem.TryGetSpeed(1, out float speed);

		// Assert
		Assert.True(hasSpeed);
		Assert.Equal(0.9375f, speed, 4);
	}

	[Fact]
	public void ResetSpeed_RemovesRegisteredSpeed()
	{
		// Arrange
		Xion xion = new(1);
		PlayerSpeedSystem speedSystem = PlayerSpeedSystem.Get();
		xion.speedUp();

		// Act
		xion.resetSpeed();
		bool hasSpeed = speedSystem.TryGetSpeed(1, out float speed);

		// Assert
		Assert.False(hasSpeed);
		Assert.Equal(0.0f, speed, 4);
	}
}
