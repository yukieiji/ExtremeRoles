using System;
using System.Linq;
using System.Reflection;

using AmongUs.Data;
using Epic.OnlineServices;
using HarmonyLib;
using InnerNet;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

using ExtremeRoles.DebugApi.State;

namespace ExtremeRoles.DebugApi.Patches.RemoveAccount;

#nullable enable

[HarmonyPatch]
public static class EOSManagerRunLoginPatch
{
	public static bool Prepare()
	{
		if (TargetMethod() is not null)
		{
			return true;
		}

		ExtremeRolesDebugApiPlugin.Instance.Provider
			.GetRequiredService<IDebugApiLogger>()
			.LogWarning("EOSManager.RunLogin target method not found; skipping patch.");
		return false;
	}

	public static MethodBase? TargetMethod()
	{
		Type? type = typeof(EOSManager)
			.GetNestedTypes(AccessTools.all)
			.FirstOrDefault(t => t.Name.Contains(nameof(EOSManager.RunLogin)));
		if (type is null)
		{
			return null;
		}

		return AccessTools.Method(type, nameof(Il2CppSystem.Collections.IEnumerator.MoveNext));
	}

	public static bool Prefix(ref bool __result)
	{
		if (EOSManager.Instance != null)
		{
			EOSManager.Instance.IsAllowedOnline(true);
		}

		__result = false;
		return false;
	}
}

[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.Awake))]
public static class EOSManagerAwakePatch
{
	private static readonly PropertyInfo? localUserIdProperty =
		typeof(EpicManager).GetProperty("localUserId", BindingFlags.Static | BindingFlags.Public);

	public static bool Prefix(EOSManager __instance)
	{
		DestroyableSingleton<EOSManager>._instance = __instance;
		if (__instance.DontDestroy)
		{
			UnityEngine.Object.DontDestroyOnLoad(__instance.gameObject);
		}

		__instance.platformInitialized = true;
		localUserIdProperty?.SetValue(null, new EpicAccountId());

		DataManager.Player.Account.LoginStatus = EOSManager.AccountLoginStatus.LoggedIn;
		DataManager.Settings.Multiplayer.ChatMode = QuickChatModes.FreeChatOrQuickChat;

		__instance.userId = new ProductUserId();
		__instance.hasRunLoginFlow = true;
		__instance.loginFlowFinished = true;

		return false;
	}
}

[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.HasFinishedLoginFlow))]
public static class EOSManagerHasFinishedLoginFlowPatch
{
	public static bool Prefix(out bool __result)
	{
		__result = true;
		return false;
	}
}

[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.ContinueInOfflineMode))]
public static class EOSManagerContinueInOfflineModePatch
{
	public static bool Prefix()
	{
		return false;
	}
}

[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.LoginWithCorrectPlatform))]
public static class EOSManagerLoginWithCorrectPlatformPatch
{
	public static bool Prefix()
	{
		return false;
	}
}

[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.ProductUserId), MethodType.Getter)]
public static class EOSManagerProductUserIdPatch
{
	public static bool Prefix(out string __result)
	{
		__result = string.Empty;
		return false;
	}
}

[HarmonyPatch(typeof(EOSManager), nameof(EOSManager.UserIDToken), MethodType.Getter)]
public static class EOSManagerUserIDTokenPatch
{
	public static bool Prefix(out string? __result)
	{
		__result = null;
		return false;
	}
}
