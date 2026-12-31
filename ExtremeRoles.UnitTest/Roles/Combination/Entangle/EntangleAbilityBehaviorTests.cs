using System;

using Moq;
using TMPro;
using UnityEngine;
using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Roles.Combination.Entangle;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Entangle;

[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public sealed class EntangleAbilityBehaviorTests : IDisposable
{
	private sealed class StubEntangleAbilitySource : IEntangleAbilitySource
	{
		public bool CanUseResult { get; set; } = true;
		public bool UseAbilityResult { get; set; } = true;
		public int RemainingCount { get; set; } = 2;
		public bool AlivePartner { get; set; } = true;
		public float CoolDownTimer { get; set; } = 0.0f;
		public int IsAbilityUseCallCount { get; private set; }
		public int SyncSharedCountCallCount { get; private set; }
		public int LastSyncedSharedCount { get; private set; } = -1;
		public Action? OnUseAbility { get; set; }

		public bool IsAbilityUse()
		{
			this.IsAbilityUseCallCount++;
			return this.CanUseResult;
		}

		public bool UseAbility()
		{
			if (!this.UseAbilityResult)
			{
				return false;
			}

			this.OnUseAbility?.Invoke();
			return true;
		}

		public int GetRemainingCount()
		{
			return this.RemainingCount;
		}

		public bool HasAlivePartner()
		{
			return this.AlivePartner;
		}

		public float GetCoolDownTimer()
		{
			return this.CoolDownTimer;
		}

		public void SyncSharedCountFromExternal(int newCount)
		{
			this.SyncSharedCountCallCount++;
			this.LastSyncedSharedCount = newCount;
		}
	}

	private readonly RoleTestContext context;

	public EntangleAbilityBehaviorTests()
	{
		this.context = new RoleTestContext();
	}

	public void Dispose()
	{
		this.context.Dispose();
	}

	[Fact]
	public void Update_WhenRemainingCountZero_ReturnsNoneAndSyncsCount()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource
		{
			RemainingCount = 0,
			AlivePartner = true,
			CoolDownTimer = 0.0f,
		};
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);
		behavior.SetAbilityCount(3);

		// Act
		AbilityState state = behavior.Update(AbilityState.Ready);

		// Assert
		Assert.Equal(AbilityState.None, state);
		Assert.Equal(0, behavior.AbilityCount);
	}

	[Fact]
	public void Update_WhenNoAlivePartner_ReturnsStop()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource
		{
			RemainingCount = 2,
			AlivePartner = false,
			CoolDownTimer = 5.0f,
		};
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);

		// Act
		AbilityState state = behavior.Update(AbilityState.CoolDown);

		// Assert
		Assert.Equal(AbilityState.Stop, state);
		Assert.Equal(2, behavior.AbilityCount);
	}

	[Theory]
	[InlineData(10.0f, AbilityState.CoolDown)]
	[InlineData(0.0f, AbilityState.Ready)]
	public void Update_WhenAlivePartnerExists_ReflectsSharedCooldownTimer(
		float coolTimer,
		AbilityState expectedState)
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource
		{
			RemainingCount = 2,
			AlivePartner = true,
			CoolDownTimer = coolTimer,
		};
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);

		// Act
		AbilityState state = behavior.Update(AbilityState.Stop);

		// Assert
		Assert.Equal(expectedState, state);
	}

	[Fact]
	public void TryUseAbility_WhenHostCommitsWithRemainingUses_TransitionsToCoolDown()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource
		{
			RemainingCount = 2,
			CoolDownTimer = 0.0f,
		};
		source.OnUseAbility = () =>
		{
			source.RemainingCount = 1;
			source.CoolDownTimer = 20.0f;
		};
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);

		// Act
		bool used = behavior.TryUseAbility(0.0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.True(used);
		Assert.Equal(AbilityState.CoolDown, newState);
		Assert.Equal(1, behavior.AbilityCount);
	}

	[Fact]
	public void TryUseAbility_WhenHostCommitsLastUse_TransitionsToNone()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource
		{
			RemainingCount = 1,
			CoolDownTimer = 0.0f,
		};
		source.OnUseAbility = () =>
		{
			source.RemainingCount = 0;
			source.CoolDownTimer = 20.0f;
		};
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);

		// Act
		bool used = behavior.TryUseAbility(0.0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.True(used);
		Assert.Equal(AbilityState.None, newState);
		Assert.Equal(0, behavior.AbilityCount);
	}

	[Fact]
	public void TryUseAbility_WhenAwaitingHostCommit_KeepsCurrentState()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource
		{
			RemainingCount = 2,
			CoolDownTimer = 0.0f,
		};
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);

		// Act
		bool used = behavior.TryUseAbility(0.0f, AbilityState.Ready, out AbilityState newState);

		// Assert
		Assert.True(used);
		Assert.Equal(AbilityState.Ready, newState);
		Assert.Equal(2, behavior.AbilityCount);
	}

	[Theory]
	[InlineData(1.0f, AbilityState.Ready, 2, 0.0f, true)]
	[InlineData(0.0f, AbilityState.CoolDown, 2, 0.0f, true)]
	[InlineData(0.0f, AbilityState.Ready, 0, 0.0f, true)]
	[InlineData(0.0f, AbilityState.Ready, 2, 5.0f, true)]
	[InlineData(0.0f, AbilityState.Ready, 2, 0.0f, false)]
	public void TryUseAbility_WhenBlockedOrFailed_ReturnsFalseAndKeepsState(
		float timer,
		AbilityState curState,
		int remaining,
		float coolTimer,
		bool abilityResult)
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource
		{
			RemainingCount = remaining,
			CoolDownTimer = coolTimer,
			UseAbilityResult = abilityResult,
		};
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);

		// Act
		bool used = behavior.TryUseAbility(timer, curState, out AbilityState newState);

		// Assert
		Assert.False(used);
		Assert.Equal(curState, newState);
		Assert.Equal(remaining, behavior.AbilityCount);
	}

	[Theory]
	[InlineData(true, 2, true, 1)]
	[InlineData(false, 2, false, 1)]
	[InlineData(true, 0, false, 0)]
	public void IsUse_ShortCircuitsWhenCountZeroAndDelegatesToSource(
		bool canUse,
		int count,
		bool expected,
		int expectedSourceCalls)
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource
		{
			CanUseResult = canUse,
			RemainingCount = count,
		};
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);
		behavior.SetAbilityCount(count);

		// Act
		bool usable = behavior.IsUse();

		// Assert
		Assert.Equal(expected, usable);
		Assert.Equal(expectedSourceCalls, source.IsAbilityUseCallCount);
	}

	[Fact]
	public void SetAbilityCount_WhenNegative_ClampsToZero()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource();
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);
		this.context.SetProgressState(GameProgressSystem.Progress.None);

		// Act
		behavior.SetAbilityCount(-3);

		// Assert
		Assert.Equal(0, behavior.AbilityCount);
		Assert.Equal(0, source.SyncSharedCountCallCount);
	}

	[Fact]
	public void SetAbilityCount_DuringTaskPhase_SyncsSharedCountAndFormatsText()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource();
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);
		behavior.Initialize(this.context.KillButtonMock.Object);
		behavior.SetButtonTextFormat("count:{0}");
		TextMeshPro countText = this.context.KillButtonMock.Object.cooldownTimerText;
		this.context.SetProgressState(GameProgressSystem.Progress.Task);

		// Act
		behavior.SetAbilityCount(4);

		// Assert
		Assert.Equal(4, behavior.AbilityCount);
		Assert.Equal("count:{0}", countText.text);
		Assert.Equal(1, source.SyncSharedCountCallCount);
		Assert.Equal(4, source.LastSyncedSharedCount);
	}

	[Fact]
	public void Hide_DeactivatesCountTextGameObject()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource();
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);
		behavior.Initialize(this.context.KillButtonMock.Object);
		Mock<GameObject> goMock = Mock.Get(this.context.KillButtonMock.Object.cooldownTimerText.gameObject);

		// Act
		behavior.Hide();

		// Assert
		goMock.Verify(g => g.SetActive(false), Times.Once);
	}

	[Fact]
	public void Show_ActivatesCountTextGameObject()
	{
		// Arrange
		StubEntangleAbilitySource source = new StubEntangleAbilitySource();
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior("Entangle", null!, source);
		behavior.Initialize(this.context.KillButtonMock.Object);
		Mock<GameObject> goMock = Mock.Get(this.context.KillButtonMock.Object.cooldownTimerText.gameObject);

		// Act
		behavior.Show();

		// Assert
		goMock.Verify(g => g.SetActive(true), Times.Once);
	}
}
