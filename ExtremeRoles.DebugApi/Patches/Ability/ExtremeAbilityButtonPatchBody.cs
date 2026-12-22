using System;
using System.Runtime.CompilerServices;

using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

using ExtremeRoles.DebugApi.Input;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.SystemType;

namespace ExtremeRoles.DebugApi.Patches.Ability;

#nullable enable

internal sealed class ExtremeAbilityButtonPatchBody(IAbilityEventRecorder recorder)
{
	private readonly IAbilityEventRecorder recorder = recorder;

	public void OnClickPrefix(ExtremeAbilityButton button)
	{
		if (button is null)
		{
			return;
		}

		int key = RuntimeHelpers.GetHashCode(button);
		string buttonText = button.Behavior?.Graphic.Text ?? string.Empty;
		string previousState = button.State.ToString();
		bool isLocked = ButtonLockSystem.IsAbilityButtonLock();
		bool isUse = button.Behavior is not null && button.Behavior.IsUse();

		this.recorder.BeginClick(key, buttonText, previousState, isLocked, isUse);
	}

	public void OnClickPostfix(ExtremeAbilityButton button)
	{
		if (button is null)
		{
			return;
		}

		int key = RuntimeHelpers.GetHashCode(button);
		string newState = button.State.ToString();

		this.recorder.EndClick(key, newState, Time.frameCount, DateTimeOffset.UtcNow);
	}

	public string SetStatusPrefix(ExtremeAbilityButton button)
	{
		if (button is null)
		{
			return string.Empty;
		}

		return button.State.ToString();
	}

	public void SetStatusPostfix(ExtremeAbilityButton button, string previousState)
	{
		if (button is null)
		{
			return;
		}

		int key = RuntimeHelpers.GetHashCode(button);
		string buttonText = button.Behavior?.Graphic.Text ?? string.Empty;
		string newState = button.State.ToString();

		this.recorder.RecordStateChange(
			key,
			buttonText,
			previousState,
			newState,
			Time.frameCount,
			DateTimeOffset.UtcNow);
	}
}

[HarmonyPatch(typeof(ExtremeAbilityButton), "onClick")]
internal static class ExtremeAbilityButtonOnClickPatch
{
	public static void Prefix(ExtremeAbilityButton __instance)
	{
		ExtremeRolesDebugApiPlugin.Instance.Provider
			.GetRequiredService<ExtremeAbilityButtonPatchBody>()
			.OnClickPrefix(__instance);
	}

	public static void Postfix(ExtremeAbilityButton __instance)
	{
		ExtremeRolesDebugApiPlugin.Instance.Provider
			.GetRequiredService<ExtremeAbilityButtonPatchBody>()
			.OnClickPostfix(__instance);
	}
}

[HarmonyPatch(typeof(ExtremeAbilityButton), "setStatus")]
internal static class ExtremeAbilityButtonSetStatusPatch
{
	public static void Prefix(ExtremeAbilityButton __instance, out string __state)
	{
		__state = ExtremeRolesDebugApiPlugin.Instance.Provider
			.GetRequiredService<ExtremeAbilityButtonPatchBody>()
			.SetStatusPrefix(__instance);
	}

	public static void Postfix(ExtremeAbilityButton __instance, string __state)
	{
		ExtremeRolesDebugApiPlugin.Instance.Provider
			.GetRequiredService<ExtremeAbilityButtonPatchBody>()
			.SetStatusPostfix(__instance, __state);
	}
}
