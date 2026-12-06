using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles.Solo.Impostor.Tracer;

using Moq;

using UnityEngine;

using Xunit;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Solo.Impostor.Tracer;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class TracerRoleTests
{
	private const float KillCoolOffset = 2.0f;

	private sealed class DummyBehavior : BehaviorBase
	{
		public DummyBehavior() : base("dummy", (Sprite)null!)
		{ }

		public override void Initialize(ActionButton button)
		{ }

		public override void AbilityOff()
		{ }

		public override void ForceAbilityOff()
		{ }

		public override bool IsUse()
			=> false;

		public override AbilityState Update(AbilityState curState)
			=> curState;

		public override bool TryUseAbility(
			float timer,
			AbilityState curState,
			out AbilityState newState)
		{
			newState = curState;
			return false;
		}
	}

	public TracerRoleTests()
	{
		MockSetupHelper.SetupUnityCommonMocks();
		MockSetupHelper.SetupPaletteHelpers();

		var mockLocalPlayer = MockSetupHelper.SetupPlayerControlMocks();
		mockLocalPlayer.SetupGet(p => p.PlayerId).Returns((byte)1);

		PlayerCache.RemovePlayerControl(_ => true);
	}

	private static TracerStatus CreateStatus(bool useMeetingButton = true)
		=> new TracerStatus(0.7f, useMeetingButton, KillCoolOffset, effectOnAdmin: true);

	private static void SetStatus(TracerRole role, TracerStatus status)
		=> typeof(TracerRole)
			.GetField("status", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, status);

	private static void SetTarget(TracerRole role, PlayerControl? target)
		=> typeof(TracerRole)
			.GetField("target", BindingFlags.NonPublic | BindingFlags.Instance)!
			.SetValue(role, target);

	private static ExtremeAbilityButton CreateButton(BehaviorBase behavior)
	{
		var button = (ExtremeAbilityButton)RuntimeHelpers.GetUninitializedObject(typeof(ExtremeAbilityButton));
		typeof(ExtremeAbilityButton)
			.GetProperty(nameof(ExtremeAbilityButton.Behavior), BindingFlags.Public | BindingFlags.Instance)!
			.GetSetMethod(nonPublic: true)!
			.Invoke(button, new object[] { behavior });
		return button;
	}

	private static Mock<PlayerControl> CreatePlayerMock(byte playerId)
	{
		var mockPlayer = new Mock<PlayerControl>(IntPtr.Zero);
		mockPlayer.SetupGet(p => p.PlayerId).Returns(playerId);
		return mockPlayer;
	}

	private static CountBehavior CreateCountBehavior(int abilityCount)
	{
		var behavior = new CountBehavior(
			"test",
			(Sprite)null!,
			canUse: () => true,
			ability: () => true);
		behavior.SetAbilityCount(abilityCount);
		return behavior;
	}

	[Fact]
	public void UseAbility_WhenStatusIsNull_ReturnsFalse()
	{
		var role = new TracerRole();

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenTargetNotSet_ReturnsFalse()
	{
		var role = new TracerRole();
		SetStatus(role, CreateStatus());

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.False(result);
	}

	[Fact]
	public void UseAbility_WhenTargetSet_RegistersTargetAndReturnsTrue()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);
		var mockTarget = CreatePlayerMock(2);
		SetTarget(role, mockTarget.Object);

		// Act
		bool result = role.UseAbility();

		// Assert
		Assert.True(result);
		Assert.True(status.IsTargetPlayer(2));
		Assert.Single(status.TargetPlayer);
	}

	[Fact]
	public void ResetOnMeetingStart_ResetsStatusOffset()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);
		status.AddOffset();

		// Act
		role.ResetOnMeetingStart();

		// Assert
		Assert.Equal(0.0f, status.Offset);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenTargetPlayer_AddsKillCoolOffset()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);
		var mockTarget = CreatePlayerMock(2);
		status.AddTargetPlayer(mockTarget.Object);

		// Act
		bool result = role.TryRolePlayerKillTo(
			CreatePlayerMock(1).Object,
			mockTarget.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(KillCoolOffset, status.Offset);
	}

	[Fact]
	public void TryRolePlayerKillTo_WhenNotTargetPlayer_DoesNotAddOffset()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);
		var mockTarget = CreatePlayerMock(2);

		// Act
		bool result = role.TryRolePlayerKillTo(
			CreatePlayerMock(1).Object,
			mockTarget.Object);

		// Assert
		Assert.True(result);
		Assert.Equal(0.0f, status.Offset);
	}

	[Fact]
	public void GetRolePlayerNameTag_WhenTargetPlayer_ReturnsMarkedTag()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);
		var mockTarget = CreatePlayerMock(2);
		status.AddTargetPlayer(mockTarget.Object);

		// Act
		string tag = role.GetRolePlayerNameTag(new TracerRole(), 2);

		// Assert
		Assert.Contains("×", tag);
	}

	[Fact]
	public void GetRolePlayerNameTag_WhenNotTargetPlayer_ReturnsEmpty()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);

		// Act
		string tag = role.GetRolePlayerNameTag(new TracerRole(), 2);

		// Assert
		Assert.Equal(string.Empty, tag);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenStatusIsNull_ReturnsTrue()
	{
		var role = new TracerRole();
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(mockVoteArea.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenMeetingButtonDisabled_ReturnsTrue()
	{
		var role = new TracerRole();
		SetStatus(role, CreateStatus(useMeetingButton: false));
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(mockVoteArea.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenButtonNotSet_ReturnsTrue()
	{
		var role = new TracerRole();
		SetStatus(role, CreateStatus());
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(mockVoteArea.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenBehaviorNotCountBehavior_ReturnsTrue()
	{
		var role = new TracerRole();
		SetStatus(role, CreateStatus());
		role.Button = CreateButton(new DummyBehavior());
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(mockVoteArea.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenAbilityCountZero_ReturnsTrue()
	{
		var role = new TracerRole();
		SetStatus(role, CreateStatus());
		role.Button = CreateButton(CreateCountBehavior(0));
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(mockVoteArea.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenAlreadyMarkedPlayer_ReturnsTrue()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);
		status.AddTargetPlayer(CreatePlayerMock(2).Object);
		role.Button = CreateButton(CreateCountBehavior(2));
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(mockVoteArea.Object);

		// Assert
		Assert.True(blocked);
	}

	[Fact]
	public void IsBlockMeetingButtonAbility_WhenAllConditionsMet_ReturnsFalse()
	{
		var role = new TracerRole();
		SetStatus(role, CreateStatus());
		role.Button = CreateButton(CreateCountBehavior(2));
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);

		// Act
		bool blocked = role.IsBlockMeetingButtonAbility(mockVoteArea.Object);

		// Assert
		Assert.False(blocked);
	}

	[Fact]
	public void CreateAbilityAction_WhenInstanceDead_DoesNotMarkOrConsume()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);
		var countBehavior = CreateCountBehavior(2);
		role.Button = CreateButton(countBehavior);
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);
		mockVoteArea.SetupGet(p => p.AmDead).Returns(true);

		var action = role.CreateAbilityAction(mockVoteArea.Object);

		// Act
		action.Invoke();

		// Assert
		Assert.False(status.IsTargetPlayer(2));
		Assert.Equal(2, countBehavior.AbilityCount);
	}

	[Fact]
	public void CreateAbilityAction_WhenUsable_MarksTargetAndDecreasesCount()
	{
		var role = new TracerRole();
		var status = CreateStatus();
		SetStatus(role, status);
		var mockTarget = CreatePlayerMock(2);
		PlayerCache.AddPlayerControl(mockTarget.Object);
		var countBehavior = CreateCountBehavior(2);
		role.Button = CreateButton(countBehavior);
		var mockVoteArea = new Mock<PlayerVoteArea>(IntPtr.Zero);
		mockVoteArea.SetupGet(p => p.PlayerId).Returns((byte)2);
		mockVoteArea.SetupGet(p => p.AmDead).Returns(false);

		var action = role.CreateAbilityAction(mockVoteArea.Object);

		// Act
		action.Invoke();

		// Assert
		Assert.True(status.IsTargetPlayer(2));
		Assert.Equal(1, countBehavior.AbilityCount);
	}
}
