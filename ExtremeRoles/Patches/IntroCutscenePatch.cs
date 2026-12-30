using System.Collections;

using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;

using ExtremeRoles.Core.Abstract;
using ExtremeRoles.GameMode;
using ExtremeRoles.GameMode.IntroRunner;
using ExtremeRoles.Module;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface;

using Il2CppIEnumerator = Il2CppSystem.Collections.IEnumerator;
using PlayerIl2CppList = Il2CppSystem.Collections.Generic.List<PlayerControl>;

#nullable enable

namespace ExtremeRoles.Patches;

public sealed class IntroCutsceneBeginPatchBody(
	IModLogger logger,
	IGameRuntime gameRuntime)
{
	private readonly IModLogger _logger = logger;
	private readonly IGameRuntime _gameRuntime = gameRuntime;

	public void BeginImpostorPrefix(IntroCutscene __instance, ref PlayerIl2CppList yourTeam)
	{
		if (!_gameRuntime.TryGetGameContext(out var ctx))
		{
			return;
		}

		commonBeginPrefix(ctx, __instance, ref yourTeam);
		addFakeTeam(ctx, yourTeam, ExtremeRoleType.Impostor);
	}

	public void BeginImpostorPostfix(IntroCutscene __instance)
	{
		CommonBeginPostfix(__instance);
	}

	public void BeginCrewmatePrefix(IntroCutscene __instance, ref PlayerIl2CppList teamToDisplay)
	{
		if (!_gameRuntime.TryGetGameContext(out var ctx))
		{
			return;
		}

		commonBeginPrefix(ctx, __instance, ref teamToDisplay);
	}

	public void BeginCrewmatePostfix(IntroCutscene __instance)
	{
		CommonBeginPostfix(__instance);
	}

	private void commonBeginPrefix(IGameContext ctx, IntroCutscene instance, ref PlayerIl2CppList yourTeam)
	{
		setupIntroTeamIcons(ctx, ref yourTeam);
		setupPlayerPrefab(instance);
	}

	public void CommonBeginPostfix(IntroCutscene instance)
	{
		if (!_gameRuntime.TryGetGameContext(out var ctx))
		{
			return;
		}

		setupIntroTeam(ctx, instance);
		setupRole(ctx);
	}

	private void addFakeTeam(IGameContext ctx, PlayerIl2CppList team, ExtremeRoleType temaId)
	{
		byte localPlayerId = PlayerControl.LocalPlayer.PlayerId;
		foreach (var (playerId, role) in ctx.Roles.All)
		{
			if (playerId == localPlayerId)
			{
				continue;
			}
			if (tryAddFakeTeam(playerId, role, team, temaId))
			{
				continue;
			}

			if (role is MultiAssignRoleBase multiAssignRole &&
				multiAssignRole.AnotherRole is not null &&
				tryAddFakeTeam(playerId, multiAssignRole.AnotherRole, team, temaId))
			{
				continue;
			}
		}
	}

	private bool tryAddFakeTeam(
		byte playerId,
		SingleRoleBase role,
		PlayerIl2CppList impTeam,
		ExtremeRoleType teamId)
	{
		if (role.Status is IRoleFakeIntro mainFake &&
			mainFake.FakeTeam == teamId)
		{
			var player = Helper.Player.GetPlayerControlById(playerId);
			impTeam.Add(player);
			_logger.LogTrace($"Add fake {teamId}: {playerId}");
			return true;
		}
		return false;
	}

	private void setupIntroTeam(IGameContext ctx, IntroCutscene instance)
	{
		var role = ctx.Roles.GetLocalPlayerRole();
		var text = instance.TeamTitle;

		if (role.IsNeutral())
		{
			var (main, sub) = ctx.Roles.GetInterfaceCastedLocalRole<IRoleAwake<RoleTypes>>();
			if ((main is not null && !main.IsAwake) ||
				(sub is not null && !sub.IsAwake))
			{
				return;
			}

			instance.BackgroundBar.material.color = ColorPalette.NeutralColor;
			instance.ImpostorText.text = Tr.GetString("neutralIntro");

			text.text = Tr.GetString("Neutral");
			text.color = ColorPalette.NeutralColor;
		}
		else if (role.Core.Id is ExtremeRoleId.Xion)
		{
			instance.BackgroundBar.material.color = ColorPalette.XionBlue;
			instance.ImpostorText.text = Tr.GetString("youAreNewRuleEditor");

			text.text = Tr.GetString("yourHost");
			text.color = ColorPalette.XionBlue;
		}
		else if (role.IsLiberal())
		{
			instance.BackgroundBar.material.color = ColorPalette.LiberalColor;
			int targetIndex = RandomGenerator.Instance.Next(3);
			instance.ImpostorText.text = 
				ctx.CanSeeOtherLiberal ? 
				Tr.GetString($"liberalIntro{targetIndex}") : Tr.GetString($"liberalIntroHide{targetIndex}");

			text.text = Tr.GetString("Liberal");
			text.color = ColorPalette.LiberalColor;
		}
	}

	private void setupRole(IGameContext ctx)
	{
		var localRole = ctx.Roles.GetLocalPlayerRole();
		if (localRole is IRoleSpecialSetUp setUpRole)
		{
			setUpRole.IntroBeginSetUp();
		}

		if (localRole is MultiAssignRoleBase multiAssignRole &&
			multiAssignRole.AnotherRole is IRoleSpecialSetUp multiSetUpRole)
		{
			multiSetUpRole.IntroBeginSetUp();
		}
	}

	public static void setupPlayerPrefab(IntroCutscene __instance)
	{
		Prefab.PlayerPrefab = UnityEngine.Object.Instantiate(
			__instance.PlayerPrefab);
		UnityEngine.Object.DontDestroyOnLoad(Prefab.PlayerPrefab);
		Prefab.PlayerPrefab.name = "poolablePlayerPrefab";
		Prefab.PlayerPrefab.gameObject.SetActive(false);
	}

	public	void setupIntroTeamIcons(IGameContext ctx,
		ref PlayerIl2CppList yourTeam)
	{

		var role = ctx.Roles.GetLocalPlayerRole();

		if (ctx.CanSeeOtherLiberal && role.IsLiberal())
		{
			yourTeam.Clear();
			foreach (var p in PlayerCache.AllPlayerControl)
			{
				if (ctx.Roles.TryGetRole(p.PlayerId, out var r) && r.IsLiberal())
				{
					yourTeam.Add(p);
				}
			}
		}
		// Intro solo teams
		else if (role.IsNeutral() || role.Core.Id is ExtremeRoleId.Xion)
		{
			var (main, sub) = ctx.Roles.GetInterfaceCastedLocalRole<IRoleAwake<RoleTypes>>();
			if ((main is not null && !main.IsAwake) || (sub is not null && !sub.IsAwake))
			{
				return;
			}

			var soloTeam = new PlayerIl2CppList();
			soloTeam.Add(PlayerControl.LocalPlayer);
			yourTeam = soloTeam;
		}
	}
}

public sealed class IntroCutsceneCoBeginPatchBody(
	IGameProgress progress,
	IGameRuntimeStarter starter)
{
	private readonly IGameProgress _progress = progress;
	private readonly IGameRuntimeStarter _starter = starter;

	public bool CoBeginPrefix(
		IntroCutscene instance, ref Il2CppIEnumerator __result)
	{
		_starter.Start();
		_progress.Current = GameProgressSystem.Progress.IntroStart;

		IIntroRunner? runnner = ExtremeGameModeManager.Instance.GetIntroRunner();
		if (runnner is null)
		{
			return true;
		}

		__result = runnner.CoRunIntro(instance).WrapToIl2Cpp();
		return false;
	}
}

public sealed class IntroCutsceneShowRolePatchBody(IGameRuntime runtime)
{
	private readonly IGameRuntime _runtime = runtime;

	public bool ShowRolePrefix(
		IntroCutscene instance, ref Il2CppIEnumerator __result)
	{
		if (!_runtime.TryGetGameContext(out var ctx))
		{
			return true;
		}

		var role = ctx.Roles.GetLocalPlayerRole();
		if (role.IsVanillaRole() ||
			(role is IRoleAwake<RoleTypes> awakeVanillaRole && !awakeVanillaRole.IsAwake))
		{
			return true;
		}

		__result = showRoleText(role, instance).WrapToIl2Cpp();
		return false;
	}

	private static IEnumerator showRoleText(
		SingleRoleBase role,
		IntroCutscene instance)
	{
		var text = instance.RoleBlurbText;
		var youAreText = instance.YouAreText;
		var roleText = instance.RoleText;

		youAreText.color = role.GetNameColor();
		roleText.text = role.GetColoredRoleName();
		roleText.color = role.GetNameColor();

		text.color = role.GetNameColor();
		string desc = role.GetIntroDescription();

		if (role.Core.Id is ExtremeRoleId.Lover
			or ExtremeRoleId.Sharer
			or ExtremeRoleId.Buddy)
		{
			if (role is MultiAssignRoleBase multiAssignRole &&
				multiAssignRole.AnotherRole != null)
			{
				text.fontSize *= 0.45f;
			}
			if (role.IsImpostor())
			{
				desc =
					$"{desc}\n{Tr.GetString("impostorIntroText")}";
			}
			else if (role.IsCrewmate() && role.HasTask())
			{
				desc = $"{desc}\n{Tr.GetString("crewIntroText")}";
			}
		}
		text.text = desc;

		SoundManager.Instance.PlaySound(
			PlayerControl.LocalPlayer.Data.Role.IntroSound, false, 1f);

		youAreText.gameObject.SetActive(true);
		roleText.gameObject.SetActive(true);
		text.gameObject.SetActive(true);

		var crewmate = instance.ourCrewmate;
		if (crewmate == null)
		{
			crewmate = instance.CreatePlayer(
				0, 1, PlayerControl.LocalPlayer.Data, false);
			crewmate.gameObject.SetActive(false);
		}
		crewmate.gameObject.SetActive(true);
		crewmate.transform.localPosition = new Vector3(0f, -1.05f, -18f);
		crewmate.transform.localScale = new Vector3(1f, 1f, 1f);

		yield return new WaitForSeconds(2.5f);

		youAreText.gameObject.SetActive(false);
		roleText.gameObject.SetActive(false);
		text.gameObject.SetActive(false);
		crewmate.gameObject.SetActive(false);
	}
}


public static class IntroCutsceneBeginPatch
{
	private static IntroCutsceneBeginPatchBody? body;

	private static IntroCutsceneBeginPatchBody getBody()
	{
		if (body is null)
		{
			body = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<IntroCutsceneBeginPatchBody>();
		}
		return body;
	}

	public static void BeginImpostorPrefix(
		IntroCutscene instance,
		ref PlayerIl2CppList yourTeam)
	{
		getBody().BeginImpostorPrefix(instance, ref yourTeam);
	}

	public static void BeginImpostorPostfix(IntroCutscene instance)
	{
		getBody().BeginImpostorPostfix(instance);
	}

	public static void BeginCrewmatePrefix(
		IntroCutscene instance,
		ref PlayerIl2CppList teamToDisplay)
	{
		getBody().BeginCrewmatePrefix(instance, ref teamToDisplay);
	}

	public static void BeginCrewmatePostfix(IntroCutscene instance)
	{
		getBody().BeginCrewmatePostfix(instance);
	}

	public static void CommonBeginPostfix(IntroCutscene instance)
	{
		getBody().CommonBeginPostfix(instance);
	}
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginImpostor))]
public static class IntroCutsceneBeginImpostorPatch
{
	public static void Prefix(
		IntroCutscene __instance,
		ref PlayerIl2CppList yourTeam)
	{
		IntroCutsceneBeginPatch.BeginImpostorPrefix(__instance, ref yourTeam);
	}

	public static void Postfix(IntroCutscene __instance)
	{
		IntroCutsceneBeginPatch.BeginImpostorPostfix(__instance);
	}
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.BeginCrewmate))]
public static class BeginCrewmatePatch
{
	public static void Prefix(
		IntroCutscene __instance,
		ref PlayerIl2CppList teamToDisplay)
	{
		IntroCutsceneBeginPatch.BeginCrewmatePrefix(__instance, ref teamToDisplay);
	}

	public static void Postfix(IntroCutscene __instance)
	{
		IntroCutsceneBeginPatch.BeginCrewmatePostfix(__instance);
	}
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.CoBegin))]
public static class IntroCutsceneCoBeginPatch
{
	private static IntroCutsceneCoBeginPatchBody? body;

	private static IntroCutsceneCoBeginPatchBody getBody()
	{
		if (body is null)
		{
			body = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<IntroCutsceneCoBeginPatchBody>();
		}
		return body;
	}

	public static bool Prefix(
		IntroCutscene __instance,
		ref Il2CppIEnumerator __result)
	{
		return getBody().CoBeginPrefix(__instance, ref __result);
	}
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.CreatePlayer))]
public static class IntroCutsceneCreatePlayerPatch
{
	public static void Postfix(
		ref PoolablePlayer __result,
		[HarmonyArgument(2)] NetworkedPlayerInfo pData,
		[HarmonyArgument(3)] bool impostorPositioning)
	{
		if (!impostorPositioning ||
			VanillaRoleProvider.IsImpostorRole(pData.Role.Role))
		{
			return;
		}

		// おそらくImpostorRedであると思われるがわからないのでImpostorのデフォルトカラーを取り出す
		// 内部的にはfor分使って呼び出してるけどどうせデフォルト役職なので早めに取り出されると思われる
		__result.SetNameColor(
			RoleManager.Instance.GetRole(RoleTypes.Impostor).NameColor);
	}
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.ShowRole))]
public static class IntroCutsceneSetUpRoleTextPatch
{
	private static IntroCutsceneShowRolePatchBody? body;

	private static IntroCutsceneShowRolePatchBody getBody()
	{
		if (body is null)
		{
			body = ExtremeRolesPlugin.Instance.Provider.GetRequiredService<IntroCutsceneShowRolePatchBody>();
		}
		return body;
	}

	public static bool Prefix(
		IntroCutscene __instance,
		ref Il2CppIEnumerator __result)
	{
		return getBody().ShowRolePrefix(__instance, ref __result);
	}
}
