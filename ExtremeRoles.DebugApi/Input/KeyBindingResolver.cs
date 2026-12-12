using System;
using System.Collections.Generic;
using System.Reflection;

using HarmonyLib;
using Rewired;
using UnityEngine;

using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Performance.Il2Cpp;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

public readonly record struct VanillaKeyBindingDto(
	int ActionId,
	string ActionName,
	IReadOnlyList<string> Keys);

public readonly record struct ExRAbilityBindingDto(
	string Slot,
	string RoleName,
	string ButtonText,
	string HotKey,
	bool IsMultiModal,
	IReadOnlyList<string> SwitchKeys);

public readonly record struct KeyBindingsSnapshotDto(
	IReadOnlyList<VanillaKeyBindingDto> Vanilla,
	IReadOnlyList<ExRAbilityBindingDto> ExRAbilities);

public sealed record ResolvedActionTarget(
	string ActionName,
	KeyCode? Key,
	int? RewiredActionId);

public static class KeyBindingResolver
{
	private static readonly MethodInfo? hotKeyGetter =
		AccessTools.PropertyGetter(typeof(ExtremeAbilityButton), "HotKey");

	public static KeyBindingsSnapshotDto GetSnapshot()
	{
		var vanilla = new List<VanillaKeyBindingDto>();
		if (ReInput.isReady && KeyboardJoystick.player != null)
		{
			var keyboardMaps = KeyboardJoystick.player.controllers.maps.GetAllMaps(ControllerType.Keyboard);
			foreach (InputAction action in EnumerateIl2Cpp<InputAction>(ReInput.mapping.Actions))
			{
				var keyNames = new List<string>();
				foreach (ControllerMap map in EnumerateIl2Cpp<ControllerMap>(keyboardMaps))
				{
					foreach (ActionElementMap element in EnumerateIl2Cpp<ActionElementMap>(map.GetElementMapsWithAction(action.id)))
					{
						if (element.keyCode != KeyCode.None)
						{
							keyNames.Add(element.keyCode.ToString());
						}
					}
				}

				if (keyNames.Count > 0)
				{
					vanilla.Add(new VanillaKeyBindingDto(action.id, action.name, keyNames));
				}
			}
		}

		var exrAbilities = new List<ExRAbilityBindingDto>();
		if (PlayerControl.LocalPlayer != null &&
			ExtremeRoleManager.TryGetRole(PlayerControl.LocalPlayer.PlayerId, out SingleRoleBase? role))
		{
			AddAbilityBinding(exrAbilities, "PrimaryAbility", role);
			if (role is MultiAssignRoleBase multiRole && multiRole.AnotherRole is not null)
			{
				AddAbilityBinding(exrAbilities, "SecondaryAbility", multiRole.AnotherRole);
			}
		}

		var ghostRole = ExtremeGhostRoleManager.GetLocalPlayerGhostRole();
		if (ghostRole != null && ghostRole.Button != null)
		{
			KeyCode key = GetHotKey(ghostRole.Button);
			bool isMulti = ghostRole.Button is ExtremeMultiModalAbilityButton;
			exrAbilities.Add(new ExRAbilityBindingDto(
				"GhostAbility",
				ghostRole.Name,
				ghostRole.Button.Behavior.Graphic.Text,
				key.ToString(),
				isMulti,
				isMulti ? new[] { KeyCode.Mouse3.ToString(), KeyCode.Mouse4.ToString() } : Array.Empty<string>()));
		}

		return new KeyBindingsSnapshotDto(vanilla, exrAbilities);
	}

	public static bool TryResolveAction(string actionName, out ResolvedActionTarget? target)
	{
		target = null;
		if (string.IsNullOrWhiteSpace(actionName))
		{
			return false;
		}

		string normalized = actionName.Trim();

		if (string.Equals(normalized, "PrimaryAbility", StringComparison.OrdinalIgnoreCase) &&
			TryGetExRButton("PrimaryAbility", out ExtremeAbilityButton? primaryBtn))
		{
			target = new ResolvedActionTarget("PrimaryAbility", GetHotKey(primaryBtn!), null);
			return true;
		}

		if (string.Equals(normalized, "SecondaryAbility", StringComparison.OrdinalIgnoreCase) &&
			TryGetExRButton("SecondaryAbility", out ExtremeAbilityButton? secondaryBtn))
		{
			target = new ResolvedActionTarget("SecondaryAbility", GetHotKey(secondaryBtn!), null);
			return true;
		}

		if (string.Equals(normalized, "GhostAbility", StringComparison.OrdinalIgnoreCase) &&
			TryGetExRButton("GhostAbility", out ExtremeAbilityButton? ghostBtn))
		{
			target = new ResolvedActionTarget("GhostAbility", GetHotKey(ghostBtn!), null);
			return true;
		}

		if (string.Equals(normalized, "SwitchAbilityNext", StringComparison.OrdinalIgnoreCase))
		{
			target = new ResolvedActionTarget("SwitchAbilityNext", KeyCode.Mouse3, null);
			return true;
		}

		if (string.Equals(normalized, "SwitchAbilityPrev", StringComparison.OrdinalIgnoreCase))
		{
			target = new ResolvedActionTarget("SwitchAbilityPrev", KeyCode.Mouse4, null);
			return true;
		}

		if (ReInput.isReady && KeyboardJoystick.player != null)
		{
			foreach (InputAction action in EnumerateIl2Cpp<InputAction>(ReInput.mapping.Actions))
			{
				if (string.Equals(action.name, normalized, StringComparison.OrdinalIgnoreCase) ||
					action.name.Replace(" ", string.Empty).Equals(normalized, StringComparison.OrdinalIgnoreCase))
				{
					KeyCode? mappedKey = FindFirstKeyCodeForAction(action.id);
					target = new ResolvedActionTarget(action.name, mappedKey, action.id);
					return true;
				}
			}
		}

		return false;
	}

	public static IReadOnlyList<int> FindRewiredActionIdsForKey(KeyCode keyCode)
	{
		var ids = new List<int>();
		if (!ReInput.isReady || KeyboardJoystick.player == null)
		{
			return ids;
		}

		var keyboardMaps = KeyboardJoystick.player.controllers.maps.GetAllMaps(ControllerType.Keyboard);
		foreach (ControllerMap map in EnumerateIl2Cpp<ControllerMap>(keyboardMaps))
		{
			foreach (ActionElementMap element in EnumerateIl2Cpp<ActionElementMap>(map.AllMaps))
			{
				if (element.keyCode == keyCode && !ids.Contains(element.actionId))
				{
					ids.Add(element.actionId);
				}
			}
		}
		return ids;
	}

	public static KeyCode GetHotKey(ExtremeAbilityButton button)
	{
		if (hotKeyGetter is null)
		{
			return KeyCode.F;
		}
		object? value = hotKeyGetter.Invoke(button, null);
		return value is KeyCode keyCode ? keyCode : KeyCode.F;
	}

	private static KeyCode? FindFirstKeyCodeForAction(int actionId)
	{
		var keyboardMaps = KeyboardJoystick.player.controllers.maps.GetAllMaps(ControllerType.Keyboard);
		foreach (ControllerMap map in EnumerateIl2Cpp<ControllerMap>(keyboardMaps))
		{
			foreach (ActionElementMap element in EnumerateIl2Cpp<ActionElementMap>(map.GetElementMapsWithAction(actionId)))
			{
				if (element.keyCode != KeyCode.None)
				{
					return element.keyCode;
				}
			}
		}
		return null;
	}

	private static bool TryGetExRButton(string slot, out ExtremeAbilityButton? button)
	{
		button = null;
		if (slot == "GhostAbility")
		{
			var ghostRole = ExtremeGhostRoleManager.GetLocalPlayerGhostRole();
			if (ghostRole != null && ghostRole.Button != null)
			{
				button = ghostRole.Button;
				return true;
			}
			return false;
		}

		if (PlayerControl.LocalPlayer == null ||
			!ExtremeRoleManager.TryGetRole(PlayerControl.LocalPlayer.PlayerId, out SingleRoleBase? role))
		{
			return false;
		}

		if (slot == "PrimaryAbility" && role is IRoleAbility abilityRole && abilityRole.Button != null)
		{
			button = abilityRole.Button;
			return true;
		}

		if (slot == "SecondaryAbility" &&
			role is MultiAssignRoleBase multiRole &&
			multiRole.AnotherRole is IRoleAbility anotherAbility &&
			anotherAbility.Button != null)
		{
			button = anotherAbility.Button;
			return true;
		}

		return false;
	}

	private static void AddAbilityBinding(
		List<ExRAbilityBindingDto> list,
		string slot,
		SingleRoleBase role)
	{
		if (role is not IRoleAbility abilityRole || abilityRole.Button == null)
		{
			return;
		}

		KeyCode key = GetHotKey(abilityRole.Button);
		bool isMulti = abilityRole.Button is ExtremeMultiModalAbilityButton;
		list.Add(new ExRAbilityBindingDto(
			slot,
			role.RoleName,
			abilityRole.Button.Behavior.Graphic.Text,
			key.ToString(),
			isMulti,
			isMulti ? new[] { KeyCode.Mouse3.ToString(), KeyCode.Mouse4.ToString() } : Array.Empty<string>()));
	}

	private static IEnumerable<T> EnumerateIl2Cpp<T>(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase source)
		where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
	{
		var enumerator = source.Cast<Il2CppSystem.Collections.IEnumerable>().GetEnumerator();
		while (enumerator.MoveNext())
		{
			yield return enumerator.Current.Cast<T>();
		}
	}
}
