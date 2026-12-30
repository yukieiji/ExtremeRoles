using System.Collections.Generic;

using UnityEngine;

using ExtremeRoles.GhostRoles;
using ExtremeRoles.GhostRoles.API;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Combination;
using ExtremeRoles.Roles.Solo.Crewmate;
using ExtremeRoles.Roles.Solo.Neutral;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

internal readonly record struct LocalAbilityButtonInfo(
	AbilitySlot Slot,
	string SlotName,
	string RoleName,
	ExtremeAbilityButton Button,
	KeyCode HotKey);

internal interface ILocalAbilityButtonResolver
{
	IReadOnlyList<LocalAbilityButtonInfo> GetAllLocalButtons();
	bool TryGetButton(AbilitySlot slot, out LocalAbilityButtonInfo info);
}

internal sealed class LocalAbilityButtonResolver : ILocalAbilityButtonResolver
{
	public IReadOnlyList<LocalAbilityButtonInfo> GetAllLocalButtons()
	{
		var result = new List<LocalAbilityButtonInfo>();

		if (PlayerControl.LocalPlayer != null &&
			ExtremeRoleManager.TryGetRole(PlayerControl.LocalPlayer.PlayerId, out SingleRoleBase? role))
		{
			bool hasAnotherRole = role is MultiAssignRoleBase multi && multi.AnotherRole is not null;
			bool isSwappedAnotherHotKeyRole = role is ItakoRole || role is Imitater;
			bool isPrimaryAlwaysF = role is Traitor;

			addRoleButton(
				result,
				AbilitySlot.PrimaryAbility,
				role,
				hasAnotherRole,
				isSwappedAnotherHotKeyRole,
				isPrimaryAlwaysF);

			if (role is MultiAssignRoleBase multiRole && multiRole.AnotherRole is not null)
			{
				addRoleButton(
					result,
					AbilitySlot.SecondaryAbility,
					multiRole.AnotherRole,
					hasAnotherRole,
					isSwappedAnotherHotKeyRole,
					isPrimaryAlwaysF);
			}
		}

		GhostRoleBase? ghost = ExtremeGhostRoleManager.GetLocalPlayerGhostRole();
		if (ghost != null && ghost.Button != null)
		{
			KeyCode hotKey = (KeyCode)AbilitySlotHotKeyResolver.ResolveHotKeyCode(
				AbilitySlot.GhostAbility,
				false,
				false,
				false);
			result.Add(new LocalAbilityButtonInfo(
				AbilitySlot.GhostAbility,
				AbilitySlotHotKeyResolver.ToSlotName(AbilitySlot.GhostAbility),
				ghost.Name,
				ghost.Button,
				hotKey));
		}

		return result;
	}

	public bool TryGetButton(AbilitySlot slot, out LocalAbilityButtonInfo info)
	{
		IReadOnlyList<LocalAbilityButtonInfo> all = this.GetAllLocalButtons();
		for (int i = 0; i < all.Count; i++)
		{
			if (all[i].Slot == slot)
			{
				info = all[i];
				return true;
			}
		}

		info = default;
		return false;
	}

	private static void addRoleButton(
		List<LocalAbilityButtonInfo> list,
		AbilitySlot slot,
		SingleRoleBase role,
		bool hasAnotherRole,
		bool isSwappedAnotherHotKeyRole,
		bool isPrimaryAlwaysF)
	{
		if (role is not IRoleAbility abilityRole || abilityRole.Button == null)
		{
			return;
		}

		KeyCode hotKey = (KeyCode)AbilitySlotHotKeyResolver.ResolveHotKeyCode(
			slot,
			hasAnotherRole,
			isSwappedAnotherHotKeyRole,
			isPrimaryAlwaysF);

		list.Add(new LocalAbilityButtonInfo(
			slot,
			AbilitySlotHotKeyResolver.ToSlotName(slot),
			role.GetRoleName(),
			abilityRole.Button,
			hotKey));
	}
}
