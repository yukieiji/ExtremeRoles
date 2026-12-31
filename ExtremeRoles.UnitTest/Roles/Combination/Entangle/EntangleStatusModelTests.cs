using Xunit;

using ExtremeRoles.Roles.Combination.Entangle;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Entangle;

public sealed class EntangleStatusModelTests
{
	[Theory]
	[InlineData(true, true, false)]
	[InlineData(true, false, false)]
	[InlineData(false, false, true)]
	[InlineData(false, true, true)]
	public void UpdatePartnerStatus_UpdatesFlagsAndDeadAbilityState(
		bool hasAlivePartner,
		bool hasSwappablePartner,
		bool expectedIsDeadAbility)
	{
		// Arrange
		EntangleStatusModel model = new EntangleStatusModel(3, 30.0f);

		// Act
		model.UpdatePartnerStatus(hasAlivePartner, hasSwappablePartner);

		// Assert
		Assert.Equal(hasAlivePartner, model.HasAlivePartner);
		Assert.Equal(hasSwappablePartner, model.HasSwappablePartner);
		Assert.Equal(expectedIsDeadAbility, model.IsDeadAbility);
	}
}
