using ExtremeRoles.DebugApi.Input;
using Xunit;

namespace ExtremeRoles.DebugApi.UnitTest.Input;

public sealed class AbilitySlotHotKeyResolverTests
{
	[Theory]
	[InlineData(null, "PrimaryAbility")]
	[InlineData("", "PrimaryAbility")]
	[InlineData("PrimaryAbility", "PrimaryAbility")]
	[InlineData("secondaryability", "SecondaryAbility")]
	[InlineData("GhostAbility", "GhostAbility")]
	public void TryParseSlot_ValidSlot_ReturnsTrue(string? rawSlot, string expectedSlotName)
	{
		// Arrange
		string? input = rawSlot;

		// Act
		bool ok = AbilitySlotHotKeyResolver.TryParseSlot(input, out AbilitySlot slot, out string error);
		string actualSlotName = slot.ToString();

		// Assert
		Assert.True(ok);
		Assert.Equal(expectedSlotName, actualSlotName);
		Assert.Equal(string.Empty, error);
	}

	[Fact]
	public void TryParseSlot_UnknownSlot_ReturnsFalse()
	{
		// Arrange
		string input = "TypoSlot";

		// Act
		bool ok = AbilitySlotHotKeyResolver.TryParseSlot(input, out AbilitySlot _, out string error);

		// Assert
		Assert.False(ok);
		Assert.Contains("TypoSlot", error);
	}

	[Theory]
	[InlineData(0, "PrimaryAbility")]
	[InlineData(1, "SecondaryAbility")]
	[InlineData(2, "GhostAbility")]
	public void ToSlotName_ReturnsExpectedName(int slotValue, string expectedName)
	{
		// Arrange
		AbilitySlot slot = (AbilitySlot)slotValue;

		// Act
		string name = AbilitySlotHotKeyResolver.ToSlotName(slot);

		// Assert
		Assert.Equal(expectedName, name);
	}

	[Theory]
	[InlineData(2, false, false, false, AbilitySlotHotKeyResolver.PrimaryDefaultKeyCode)]
	[InlineData(0, false, false, false, AbilitySlotHotKeyResolver.PrimaryDefaultKeyCode)]
	[InlineData(0, true, false, false, AbilitySlotHotKeyResolver.SecondarySwapKeyCode)]
	[InlineData(0, true, false, true, AbilitySlotHotKeyResolver.PrimaryDefaultKeyCode)]
	[InlineData(0, true, true, false, AbilitySlotHotKeyResolver.PrimaryDefaultKeyCode)]
	[InlineData(1, true, false, false, AbilitySlotHotKeyResolver.PrimaryDefaultKeyCode)]
	[InlineData(1, true, true, false, AbilitySlotHotKeyResolver.SecondarySwapKeyCode)]
	public void ResolveHotKeyCode_ReturnsExpectedKeyCode(
		int slotValue,
		bool hasAnotherRole,
		bool isSwappedAnotherHotKeyRole,
		bool isPrimaryAlwaysF,
		int expectedKeyCode)
	{
		// Arrange
		AbilitySlot slot = (AbilitySlot)slotValue;

		// Act
		int keyCode = AbilitySlotHotKeyResolver.ResolveHotKeyCode(
			slot,
			hasAnotherRole,
			isSwappedAnotherHotKeyRole,
			isPrimaryAlwaysF);

		// Assert
		Assert.Equal(expectedKeyCode, keyCode);
	}
}
