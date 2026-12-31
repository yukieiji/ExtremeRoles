using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.Ability.Behavior;


[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class ChargingAndActivatingCountBehaviourTests
{
    public ChargingAndActivatingCountBehaviourTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
    }

    [Fact]
    public void IsUse_ReturnsTrue_WhenCountOrChargeOrActiveAndCanUse()
    {
        bool canUseParam = true;
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => canUseParam,
            gage => true,
            () => true,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnCharge
        );

        Assert.False(behavior.IsUse());

        behavior.SetAbilityCount(1);
        Assert.True(behavior.IsUse());

        canUseParam = false;
        Assert.False(behavior.IsUse());
    }

    [Fact]
    public void TryUseAbility_ReduceOnCharge_TransitionsFromReadyToChargingToActivating()
    {
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => true,
            gage => true,
            () => true,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnCharge
        )
        {
            ActiveTime = 5.0f
        };
        behavior.SetAbilityCount(2);

        // Ready -> Charging
        bool success1 = behavior.TryUseAbility(0f, AbilityState.Ready, out var state1);
        Assert.True(success1);
        Assert.Equal(AbilityState.Charging, state1);
        Assert.Equal(1, behavior.AbilityCount);

        // Charging -> Activating
        bool success2 = behavior.TryUseAbility(0f, AbilityState.Charging, out var state2);
        Assert.True(success2);
        Assert.Equal(AbilityState.Activating, state2);
    }

    [Fact]
    public void TryUseAbility_ReduceOnActive_ReducesCountWhenTransitioningToActive()
    {
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => true,
            gage => true,
            () => true,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnActive
        )
        {
            ActiveTime = 0.0f
        };
        behavior.SetAbilityCount(1);

        // Ready -> Charging
        behavior.TryUseAbility(0f, AbilityState.Ready, out var state1);
        Assert.Equal(AbilityState.Charging, state1);
        Assert.Equal(1, behavior.AbilityCount);

        // Charging -> CoolDown
        behavior.TryUseAbility(0f, AbilityState.Charging, out var state2);
        Assert.Equal(AbilityState.CoolDown, state2);
        Assert.Equal(0, behavior.AbilityCount);
    }

    [Fact]
    public void TryUseAbility_ReduceOnActiveDone_ReducesCountOnAbilityOff()
    {
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => true,
            gage => true,
            () => true,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnActiveDone
        )
        {
            ActiveTime = 5.0f
        };
        behavior.SetAbilityCount(1);

        behavior.TryUseAbility(0f, AbilityState.Ready, out _);
        behavior.TryUseAbility(0f, AbilityState.Charging, out _);
        Assert.Equal(1, behavior.AbilityCount);

        behavior.AbilityOff();
        Assert.Equal(0, behavior.AbilityCount);
    }

    [Fact]
    public void TryUseAbility_AbnormalCases_ReturnsFalse()
    {
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => true,
            gage => false,
            () => false,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnCharge
        );
        behavior.SetAbilityCount(1);

        Assert.False(behavior.TryUseAbility(0f, AbilityState.Ready, out var state1));
        Assert.Equal(AbilityState.Ready, state1);

        Assert.False(behavior.TryUseAbility(0f, AbilityState.CoolDown, out var state2));
        Assert.Equal(AbilityState.CoolDown, state2);
    }

    [Fact]
    public void ForceAbilityOff_InvokesCallbackAndResetsFlags()
    {
        bool forceCalled = false;
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => true,
            gage => true,
            () => true,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnCharge,
            forceAbilityOff: () => forceCalled = true
        );

        behavior.ForceAbilityOff();
        Assert.True(forceCalled);
    }

    [Fact]
    public void Update_WhenChargingOrActivating_ReturnsCurrentState()
    {
        // Arrange
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => true,
            gage => true,
            () => true,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnCharge
        );
        behavior.SetAbilityCount(1);

        // Act
        AbilityState chargingState = behavior.Update(AbilityState.Charging);
        AbilityState activatingState = behavior.Update(AbilityState.Activating);

        // Assert
        Assert.Equal(AbilityState.Charging, chargingState);
        Assert.Equal(AbilityState.Activating, activatingState);
    }

    [Fact]
    public void Update_AfterSetAbilityCountDuringChargingOrActivating_KeepsReadyState()
    {
        // Arrange
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => true,
            gage => true,
            () => true,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnCharge
        );
        behavior.SetAbilityCount(1);
        behavior.SetAbilityCount(2);

        // Act
        AbilityState chargingState = behavior.Update(AbilityState.Charging);
        AbilityState readyAfterCharge = behavior.Update(AbilityState.Ready);
        behavior.SetAbilityCount(3);
        AbilityState activatingState = behavior.Update(AbilityState.Activating);
        AbilityState readyAfterActive = behavior.Update(AbilityState.Ready);

        // Assert
        Assert.Equal(AbilityState.Charging, chargingState);
        Assert.Equal(AbilityState.Ready, readyAfterCharge);
        Assert.Equal(AbilityState.Activating, activatingState);
        Assert.Equal(AbilityState.Ready, readyAfterActive);
    }

    [Fact]
    public void HideAndShow_DoesNotThrowWhenTextIsNull()
    {
        var behavior = new ChargingAndActivatingCountBehaviour(
            "Test", null!,
            (isCharge, gage) => true,
            gage => true,
            () => true,
            ChargingAndActivatingCountBehaviour.ReduceTiming.OnCharge
        );
        behavior.SetButtonTextFormat("{0}");
        behavior.Hide();
        behavior.Show();
    }
}
