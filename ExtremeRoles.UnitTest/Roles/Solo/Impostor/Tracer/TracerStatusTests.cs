using System;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles.Solo.Impostor.Tracer;
using Moq;
using Xunit;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor.Tracer;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class TracerStatusTests
{
	private const float Range = 0.7f;
	private const float KillCoolOffset = 2.0f;

	public TracerStatusTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		PlayerCache.RemovePlayerControl(_ => true);
	}

	private static TracerStatus CreateStatus(bool effectOnAdmin = true)
		=> new TracerStatus(Range, useMeetingButton: true, KillCoolOffset, effectOnAdmin);

	private static Mock<PlayerControl> CreatePlayerMock(byte playerId)
	{
		var mockPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockPlayer.SetupGet(p => p.PlayerId).Returns(playerId);
		return mockPlayer;
	}

	[Fact]
	public void AddTargetPlayer_ByPlayer_RegistersTarget()
	{
		var status = CreateStatus();
		var mockPlayer = CreatePlayerMock(2);

		// Act
		status.AddTargetPlayer(mockPlayer.Object);

		// Assert
		Assert.True(status.IsTargetPlayer(2));
		Assert.False(status.IsTargetPlayer(3));
		Assert.Single(status.TargetPlayer);
	}

	[Fact]
	public void AddTargetPlayer_ByPlayerId_WhenPlayerExists_RegistersTarget()
	{
		var status = CreateStatus();
		var mockPlayer = CreatePlayerMock(4);
		PlayerCache.AddPlayerControl(mockPlayer.Object);

		// Act
		status.AddTargetPlayer((byte)4);

		// Assert
		Assert.True(status.IsTargetPlayer(4));
		Assert.Single(status.TargetPlayer);
	}

	[Fact]
	public void AddTargetPlayer_ByPlayerId_WhenPlayerNotFound_DoesNothing()
	{
		var status = CreateStatus();

		// Act
		status.AddTargetPlayer((byte)99);

		// Assert
		Assert.False(status.IsTargetPlayer(99));
		Assert.Empty(status.TargetPlayer);
	}

	[Fact]
	public void RemoveTargetPlayer_RemovesRegisteredTarget()
	{
		var status = CreateStatus();
		var mockPlayer = CreatePlayerMock(2);
		status.AddTargetPlayer(mockPlayer.Object);

		// Act
		status.RemoveTargetPlayer(2);

		// Assert
		Assert.False(status.IsTargetPlayer(2));
		Assert.Empty(status.TargetPlayer);
	}

	[Fact]
	public void RemoveTargetPlayer_WhenNotRegistered_DoesNothing()
	{
		var status = CreateStatus();
		var mockPlayer = CreatePlayerMock(2);
		status.AddTargetPlayer(mockPlayer.Object);

		// Act
		status.RemoveTargetPlayer(3);

		// Assert
		Assert.True(status.IsTargetPlayer(2));
		Assert.Single(status.TargetPlayer);
	}

	[Fact]
	public void IsAdminTargetPlayer_WhenEffectOnAdminAndTargeted_ReturnsTrue()
	{
		var status = CreateStatus(effectOnAdmin: true);
		var mockPlayer = CreatePlayerMock(2);
		status.AddTargetPlayer(mockPlayer.Object);

		// Act
		bool isAdminTarget = status.IsAdminTargetPlayer(mockPlayer.Object);

		// Assert
		Assert.True(isAdminTarget);
	}

	[Fact]
	public void IsAdminTargetPlayer_WhenEffectOnAdminDisabled_ReturnsFalse()
	{
		var status = CreateStatus(effectOnAdmin: false);
		var mockPlayer = CreatePlayerMock(2);
		status.AddTargetPlayer(mockPlayer.Object);

		// Act
		bool isAdminTarget = status.IsAdminTargetPlayer(mockPlayer.Object);

		// Assert
		Assert.False(isAdminTarget);
	}

	[Fact]
	public void IsAdminTargetPlayer_WhenNotTargeted_ReturnsFalse()
	{
		var status = CreateStatus(effectOnAdmin: true);
		var mockPlayer = CreatePlayerMock(2);

		// Act
		bool isAdminTarget = status.IsAdminTargetPlayer(mockPlayer.Object);

		// Assert
		Assert.False(isAdminTarget);
	}

	[Fact]
	public void AddOffset_AccumulatesKillCoolOffset()
	{
		var status = CreateStatus();

		// Act
		status.AddOffset();
		status.AddOffset();

		// Assert
		Assert.Equal(KillCoolOffset * 2.0f, status.Offset);
	}

	[Fact]
	public void Reset_ZeroesOffset()
	{
		var status = CreateStatus();
		status.AddOffset();

		// Act
		status.Reset();

		// Assert
		Assert.Equal(0.0f, status.Offset);
	}
}
