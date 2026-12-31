using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using Xunit;

namespace ExtremeRoles.UnitTest.Module.Ability.Behavior;


[Collection(nameof(MockSetupHelper.SetupUnityCommonMocks))]
public class ReclickCountBehaviorTests
{
    public ReclickCountBehaviorTests()
    {
        MockSetupHelper.SetupUnityCommonMocks();
    }

    [Fact]
    public void IsUse_ReturnsTrue_WhenCountAndCanUseIsTrueOrIsActive()
    {
        bool canUseVal = true;
        var behavior = new ReclickCountBehavior(
            "Test", null!,
            () => canUseVal, () => true
        );

        Assert.False(behavior.IsUse());

        behavior.SetAbilityCount(2);
        Assert.True(behavior.IsUse());

        canUseVal = false;
        Assert.False(behavior.IsUse());
    }

    [Fact]
    public void TryUseAbility_NormalLifecycle_ReadyToActivatingToCoolDown()
    {
        var behavior = new ReclickCountBehavior(
            "Test", null!,
            () => true, () => true
        )
        {
            ActiveTime = 10.0f
        };
        behavior.SetAbilityCount(2);

        // Ready -> Activating
        bool success1 = behavior.TryUseAbility(0f, AbilityState.Ready, out var state1);
        Assert.True(success1);
        Assert.Equal(AbilityState.Activating, state1);
        Assert.Equal(1, behavior.AbilityCount);

        // Activating -> CoolDown (Reclick)
        bool success2 = behavior.TryUseAbility(0f, AbilityState.Activating, out var state2);
        Assert.True(success2);
        Assert.Equal(AbilityState.CoolDown, state2);
    }

    [Fact]
    public void TryUseAbility_AbnormalCases_ReturnsFalse()
    {
        var behavior = new ReclickCountBehavior(
            "Test", null!,
            () => true, () => false
        );
        behavior.SetAbilityCount(1);

        Assert.False(behavior.TryUseAbility(0f, AbilityState.Ready, out var state1));
        Assert.Equal(AbilityState.Ready, state1);

        Assert.False(behavior.TryUseAbility(1.0f, AbilityState.Ready, out var state2));
        Assert.Equal(AbilityState.Ready, state2);

        Assert.False(behavior.TryUseAbility(0f, AbilityState.None, out var state3));
        Assert.Equal(AbilityState.None, state3);
    }

    [Fact]
    public void AbilityOffAndForceAbilityOff_TriggersCallbacksAndResetsActive()
    {
        bool offCalled = false;
        var behavior = new ReclickCountBehavior(
            "Test", null!,
            () => true, () => true,
            abilityOff: () => offCalled = true
        );

        behavior.TryUseAbility(0f, AbilityState.Ready, out _);

        behavior.AbilityOff();
        Assert.True(offCalled);

        offCalled = false;
        behavior.ForceAbilityOff();
        Assert.True(offCalled);
    }

    [Fact]
    public void Update_WhenActivating_ReturnsActivating()
    {
        // Arrange
        var behavior = new ReclickCountBehavior("Test", null!, () => true, () => true);
        behavior.SetAbilityCount(1);

        // Act
        AbilityState state = behavior.Update(AbilityState.Activating);

        // Assert
        Assert.Equal(AbilityState.Activating, state);
    }

    [Fact]
    public void Update_AfterSetAbilityCountDuringActivating_KeepsReadyState()
    {
        // Arrange
        var behavior = new ReclickCountBehavior("Test", null!, () => true, () => true);
        behavior.SetAbilityCount(1);
        behavior.SetAbilityCount(2);

        // Act
        AbilityState activatingState = behavior.Update(AbilityState.Activating);
        AbilityState readyState = behavior.Update(AbilityState.Ready);

        // Assert
        Assert.Equal(AbilityState.Activating, activatingState);
        Assert.Equal(AbilityState.Ready, readyState);
    }

    [Fact]
    public void HideAndShow_DoesNotThrowWhenTextIsNull()
    {
        var behavior = new ReclickCountBehavior("Test", null!, () => true, () => true);
        behavior.SetButtonTextFormat("{0}");
        behavior.Hide();
        behavior.Show();
    }
}
