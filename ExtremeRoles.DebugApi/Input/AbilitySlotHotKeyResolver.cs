using System;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

internal enum AbilitySlot
{
	PrimaryAbility = 0,
	SecondaryAbility = 1,
	GhostAbility = 2,
}

internal static class AbilitySlotHotKeyResolver
{
	public const int PrimaryDefaultKeyCode = 102; // KeyCode.F
	public const int SecondarySwapKeyCode = 99; // KeyCode.C

	public static bool TryParseSlot(string? rawSlot, out AbilitySlot slot, out string error)
	{
		if (string.IsNullOrWhiteSpace(rawSlot))
		{
			slot = AbilitySlot.PrimaryAbility;
			error = string.Empty;
			return true;
		}

		string normalized = rawSlot.Trim();
		if (string.Equals(normalized, "PrimaryAbility", StringComparison.OrdinalIgnoreCase))
		{
			slot = AbilitySlot.PrimaryAbility;
			error = string.Empty;
			return true;
		}

		if (string.Equals(normalized, "SecondaryAbility", StringComparison.OrdinalIgnoreCase))
		{
			slot = AbilitySlot.SecondaryAbility;
			error = string.Empty;
			return true;
		}

		if (string.Equals(normalized, "GhostAbility", StringComparison.OrdinalIgnoreCase))
		{
			slot = AbilitySlot.GhostAbility;
			error = string.Empty;
			return true;
		}

		slot = AbilitySlot.PrimaryAbility;
		error = $"Unknown ability slot: {rawSlot}";
		return false;
	}

	public static string ToSlotName(AbilitySlot slot)
	{
		return slot switch
		{
			AbilitySlot.PrimaryAbility => "PrimaryAbility",
			AbilitySlot.SecondaryAbility => "SecondaryAbility",
			AbilitySlot.GhostAbility => "GhostAbility",
			_ => "PrimaryAbility",
		};
	}

	public static int ResolveHotKeyCode(
		AbilitySlot slot,
		bool hasAnotherRole,
		bool isSwappedAnotherHotKeyRole,
		bool isPrimaryAlwaysF)
	{
		if (slot == AbilitySlot.GhostAbility)
		{
			return PrimaryDefaultKeyCode;
		}

		if (slot == AbilitySlot.PrimaryAbility)
		{
			if (!hasAnotherRole || isPrimaryAlwaysF || isSwappedAnotherHotKeyRole)
			{
				return PrimaryDefaultKeyCode;
			}

			return SecondarySwapKeyCode;
		}

		return isSwappedAnotherHotKeyRole ? SecondarySwapKeyCode : PrimaryDefaultKeyCode;
	}
}
