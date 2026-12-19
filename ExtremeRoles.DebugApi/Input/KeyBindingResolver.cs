using System;
using System.Collections.Generic;

using Rewired;
using UnityEngine;

using ExtremeRoles.Module.Ability;

namespace ExtremeRoles.DebugApi.Input;

#nullable enable

internal readonly record struct VanillaKeyBindingDto(
	int ActionId,
	string ActionName,
	IReadOnlyList<string> Keys);

internal readonly record struct ExRAbilityBindingDto(
	string Slot,
	string RoleName,
	string ButtonText,
	string HotKey,
	bool IsMultiModal,
	IReadOnlyList<string> SwitchKeys);

internal readonly record struct KeyBindingsSnapshotDto(
	IReadOnlyList<VanillaKeyBindingDto> Vanilla,
	IReadOnlyList<ExRAbilityBindingDto> ExRAbilities);

internal sealed record ResolvedActionTarget(
	string ActionName,
	KeyCode? Key,
	int? RewiredActionId);

internal interface IKeyBindingResolver
{
	KeyBindingsSnapshotDto GetSnapshot();
	bool TryResolveAction(string actionName, out ResolvedActionTarget? target);
	IReadOnlyList<int> FindRewiredActionIdsForKey(KeyCode keyCode);
}

internal sealed class KeyBindingResolver(ILocalAbilityButtonResolver abilityResolver) : IKeyBindingResolver
{
	private readonly ILocalAbilityButtonResolver abilityResolver = abilityResolver;

	public KeyBindingsSnapshotDto GetSnapshot()
	{
		var vanilla = new List<VanillaKeyBindingDto>();
		if (ReInput.isReady && KeyboardJoystick.player != null)
		{
			Il2CppSystem.Collections.Generic.IEnumerable<ControllerMap> keyboardMaps =
				KeyboardJoystick.player.controllers.maps.GetAllMaps(ControllerType.Keyboard);
			foreach (InputAction action in enumerateIl2Cpp<InputAction>(ReInput.mapping.Actions))
			{
				var keyNames = new List<string>();
				foreach (ControllerMap map in enumerateIl2Cpp<ControllerMap>(keyboardMaps))
				{
					foreach (ActionElementMap element in enumerateIl2Cpp<ActionElementMap>(map.GetElementMapsWithAction(action.id)))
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

		IReadOnlyList<LocalAbilityButtonInfo> buttons = this.abilityResolver.GetAllLocalButtons();
		var exrAbilities = new List<ExRAbilityBindingDto>(buttons.Count);
		for (int i = 0; i < buttons.Count; i++)
		{
			LocalAbilityButtonInfo info = buttons[i];
			bool isMulti = info.Button is ExtremeMultiModalAbilityButton;
			exrAbilities.Add(new ExRAbilityBindingDto(
				info.SlotName,
				info.RoleName,
				info.Button.Behavior.Graphic.Text,
				info.HotKey.ToString(),
				isMulti,
				isMulti ? new[] { KeyCode.Mouse3.ToString(), KeyCode.Mouse4.ToString() } : Array.Empty<string>()));
		}

		return new KeyBindingsSnapshotDto(vanilla, exrAbilities);
	}

	public bool TryResolveAction(string actionName, out ResolvedActionTarget? target)
	{
		target = null;
		if (string.IsNullOrWhiteSpace(actionName))
		{
			return false;
		}

		string normalized = actionName.Trim();

		if (AbilitySlotHotKeyResolver.TryParseSlot(normalized, out AbilitySlot slot, out string _) &&
			this.abilityResolver.TryGetButton(slot, out LocalAbilityButtonInfo info))
		{
			target = new ResolvedActionTarget(info.SlotName, info.HotKey, null);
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
			foreach (InputAction action in enumerateIl2Cpp<InputAction>(ReInput.mapping.Actions))
			{
				if (string.Equals(action.name, normalized, StringComparison.OrdinalIgnoreCase) ||
					action.name.Replace(" ", string.Empty).Equals(normalized, StringComparison.OrdinalIgnoreCase))
				{
					KeyCode? mappedKey = findFirstKeyCodeForAction(action.id);
					target = new ResolvedActionTarget(action.name, mappedKey, action.id);
					return true;
				}
			}
		}

		return false;
	}

	public IReadOnlyList<int> FindRewiredActionIdsForKey(KeyCode keyCode)
	{
		var ids = new List<int>();
		if (!ReInput.isReady || KeyboardJoystick.player == null)
		{
			return ids;
		}

		Il2CppSystem.Collections.Generic.IEnumerable<ControllerMap> keyboardMaps =
			KeyboardJoystick.player.controllers.maps.GetAllMaps(ControllerType.Keyboard);
		foreach (ControllerMap map in enumerateIl2Cpp<ControllerMap>(keyboardMaps))
		{
			foreach (ActionElementMap element in enumerateIl2Cpp<ActionElementMap>(map.AllMaps))
			{
				if (element.keyCode == keyCode && !ids.Contains(element.actionId))
				{
					ids.Add(element.actionId);
				}
			}
		}
		return ids;
	}

	private static KeyCode? findFirstKeyCodeForAction(int actionId)
	{
		Il2CppSystem.Collections.Generic.IEnumerable<ControllerMap> keyboardMaps =
			KeyboardJoystick.player.controllers.maps.GetAllMaps(ControllerType.Keyboard);
		foreach (ControllerMap map in enumerateIl2Cpp<ControllerMap>(keyboardMaps))
		{
			foreach (ActionElementMap element in enumerateIl2Cpp<ActionElementMap>(map.GetElementMapsWithAction(actionId)))
			{
				if (element.keyCode != KeyCode.None)
				{
					return element.keyCode;
				}
			}
		}
		return null;
	}

	private static List<T> enumerateIl2Cpp<T>(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase source)
		where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
	{
		for (int attempt = 0; attempt < 3; attempt++)
		{
			var result = new List<T>();
			try
			{
				Il2CppSystem.Collections.IEnumerator enumerator =
					source.Cast<Il2CppSystem.Collections.IEnumerable>().GetEnumerator();
				while (enumerator.MoveNext())
				{
					result.Add(enumerator.Current.Cast<T>());
				}
				return result;
			}
			catch (Il2CppInterop.Runtime.Il2CppException)
			{
				if (attempt == 2)
				{
					return result;
				}
			}
		}
		return [];
	}
}
