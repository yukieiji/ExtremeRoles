using Xunit;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior.Interface;

namespace ExtremeRoles.UnitTest.Module.Ability.Behavior;

public sealed class ICountBehaviorTests
{
	[Theory]
	[InlineData(AbilityState.Charging, -1, AbilityState.Charging)]
	[InlineData(AbilityState.Charging, 0, AbilityState.Charging)]
	[InlineData(AbilityState.Charging, 1, AbilityState.Charging)]
	[InlineData(AbilityState.Activating, -1, AbilityState.Activating)]
	[InlineData(AbilityState.Activating, 0, AbilityState.Activating)]
	[InlineData(AbilityState.Activating, 1, AbilityState.Activating)]
	[InlineData(AbilityState.None, -1, AbilityState.None)]
	[InlineData(AbilityState.None, 0, AbilityState.None)]
	[InlineData(AbilityState.None, 1, AbilityState.CoolDown)]
	[InlineData(AbilityState.Ready, -1, AbilityState.None)]
	[InlineData(AbilityState.Ready, 0, AbilityState.None)]
	[InlineData(AbilityState.Ready, 1, AbilityState.Ready)]
	[InlineData(AbilityState.CoolDown, -1, AbilityState.None)]
	[InlineData(AbilityState.CoolDown, 0, AbilityState.None)]
	[InlineData(AbilityState.CoolDown, 1, AbilityState.CoolDown)]
	[InlineData(AbilityState.Stop, -1, AbilityState.None)]
	[InlineData(AbilityState.Stop, 0, AbilityState.None)]
	[InlineData(AbilityState.Stop, 1, AbilityState.Stop)]
	public void UpdateState_ReturnsExpectedState(
		AbilityState curState,
		int abilityCount,
		AbilityState expectedState)
	{
		// Act
		AbilityState actualState = ICountBehavior.UpdateState(curState, abilityCount);

		// Assert
		Assert.Equal(expectedState, actualState);
	}
}
