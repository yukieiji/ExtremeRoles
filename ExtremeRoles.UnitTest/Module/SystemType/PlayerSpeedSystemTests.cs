using System;
using ExtremeRoles.Module.SystemType;
using Hazel;
using Moq;
using Xunit;

#nullable enable

namespace ExtremeRoles.UnitTest.Module.SystemType;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class PlayerSpeedSystemTests
{
	private const byte LocalPlayerId = 1;

	public PlayerSpeedSystemTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupExtremeSystemTypeManagerMock();

		var mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		mockLocalPlayer.SetupGet(p => p.PlayerId).Returns(LocalPlayerId);
	}

	private static void ApplySpeedViaUpdateSystem(
		PlayerSpeedSystem system,
		byte triggerPlayerId,
		float speed)
	{
		var mockTriggerPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockTriggerPlayer.SetupGet(p => p.PlayerId).Returns(triggerPlayerId);

		var mockReader = new Mock<MessageReader>();
		mockReader.SetupSequence(r => r.ReadByte())
			.Returns(LocalPlayerId);
		mockReader.Setup(r => r.ReadSingle()).Returns(speed);

		system.UpdateSystem(mockTriggerPlayer.Object, mockReader.Object);
	}

	[Fact]
	public void Get_ReturnsSameRegisteredInstance()
	{
		// Act
		var first = PlayerSpeedSystem.Get();
		var second = PlayerSpeedSystem.Get();

		// Assert
		Assert.NotNull(first);
		Assert.Same(first, second);
	}

	[Fact]
	public void UpdateSelfSpeed_AppliesSpeedToLocalPlayer()
	{
		var system = PlayerSpeedSystem.Get();

		// Act
		system.UpdateSelfSpeed(1.5f);
		bool hasSpeed = system.TryGetSpeed(LocalPlayerId, out float speed);

		// Assert
		Assert.True(hasSpeed);
		Assert.Equal(1.5f, speed);
	}

	[Fact]
	public void UpdateSelfSpeed_WhenSecondValueSet_ReplacesPreviousSpeed()
	{
		var system = PlayerSpeedSystem.Get();
		system.UpdateSelfSpeed(1.5f);

		// Act
		system.UpdateSelfSpeed(2.5f);
		bool hasSpeed = system.TryGetSpeed(LocalPlayerId, out float speed);

		// Assert
		Assert.True(hasSpeed);
		Assert.Equal(2.5f, speed);
	}

	[Fact]
	public void UpdateSelfSpeed_WhenZero_RemovesSpeed()
	{
		var system = PlayerSpeedSystem.Get();
		system.UpdateSelfSpeed(1.5f);

		// Act
		system.UpdateSelfSpeed(0.0f);
		bool hasSpeed = system.TryGetSpeed(LocalPlayerId, out float speed);

		// Assert
		Assert.False(hasSpeed);
		Assert.Equal(0.0f, speed);
	}

	[Fact]
	public void UpdateSystem_WhenTargetIsLocalPlayer_AppliesSpeed()
	{
		var system = PlayerSpeedSystem.Get();

		// Act
		ApplySpeedViaUpdateSystem(system, triggerPlayerId: 2, speed: 0.5f);
		bool hasSpeed = system.TryGetSpeed(LocalPlayerId, out float speed);

		// Assert
		Assert.True(hasSpeed);
		Assert.Equal(0.5f, speed);
	}

	[Fact]
	public void UpdateSystem_WhenTargetIsNotLocalPlayer_Ignored()
	{
		var system = PlayerSpeedSystem.Get();

		var mockTriggerPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockTriggerPlayer.SetupGet(p => p.PlayerId).Returns((byte)2);

		var mockReader = new Mock<MessageReader>();
		mockReader.SetupSequence(r => r.ReadByte())
			.Returns((byte)5);
		mockReader.Setup(r => r.ReadSingle()).Returns(0.5f);

		// Act
		system.UpdateSystem(mockTriggerPlayer.Object, mockReader.Object);
		bool hasSpeed = system.TryGetSpeed(LocalPlayerId, out float speed);

		// Assert
		Assert.False(hasSpeed);
		Assert.Equal(0.0f, speed);
	}

	[Fact]
	public void TryGetSpeed_SumsSpeedModsFromMultipleTriggers()
	{
		var system = PlayerSpeedSystem.Get();
		ApplySpeedViaUpdateSystem(system, triggerPlayerId: 2, speed: 0.5f);

		// Act
		ApplySpeedViaUpdateSystem(system, triggerPlayerId: 3, speed: 0.2f);
		bool hasSpeed = system.TryGetSpeed(LocalPlayerId, out float speed);

		// Assert
		Assert.True(hasSpeed);
		Assert.Equal(0.7f, speed, 3);
	}

	[Fact]
	public void UpdateSystem_WhenZeroSpeed_RemovesOnlyTriggerSpeedMod()
	{
		var system = PlayerSpeedSystem.Get();
		ApplySpeedViaUpdateSystem(system, triggerPlayerId: 2, speed: 0.5f);
		ApplySpeedViaUpdateSystem(system, triggerPlayerId: 3, speed: 0.2f);

		// Act
		ApplySpeedViaUpdateSystem(system, triggerPlayerId: 3, speed: 0.0f);
		bool hasSpeed = system.TryGetSpeed(LocalPlayerId, out float speed);

		// Assert
		Assert.True(hasSpeed);
		Assert.Equal(0.5f, speed, 3);
	}
}
