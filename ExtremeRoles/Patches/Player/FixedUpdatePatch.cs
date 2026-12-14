using System.Collections.Generic;

using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;

using ExtremeRoles.GameMode;
using ExtremeRoles.GhostRoles;
using ExtremeRoles.GhostRoles.API;
using ExtremeRoles.Module.CustomMonoBehaviour;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Performance.Il2Cpp;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Extension.State;
using ExtremeRoles.Roles.API.Interface;


using PlayerHeler = ExtremeRoles.Helper.Player;

namespace ExtremeRoles.Patches.Player;

#nullable enable

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
public static class PlayerControlFixedUpdatePatch
{
	public static void Postfix(PlayerControl __instance)
	{
		if (!GameProgressSystem.IsTaskPhase ||
			PlayerControl.LocalPlayer.PlayerId != __instance.PlayerId)
		{
			return;
		}

		SingleRoleBase role = ExtremeRoleManager.GetLocalPlayerRole();
		GhostRoleBase ghostRole = ExtremeGhostRoleManager.GetLocalPlayerGhostRole();

		buttonUpdate(__instance, role, ghostRole);
		refreshRoleDescription(__instance, role, ghostRole);
	}

	private static void refreshRoleDescription(
		PlayerControl player,
		SingleRoleBase playerRole,
		GhostRoleBase playerGhostRole)
	{

		var removedTask = new List<ImportantTextTask>();
		foreach (PlayerTask task in player.myTasks.GetFastEnumerator())
		{
			if (task == null) { return; }
			if (task.gameObject.TryGetComponent<ImportantTextTask>(out var importantTask))
			{
				removedTask.Add(importantTask); // TextTask does not have a corresponding RoleInfo and will hence be deleted
			}
		}

		foreach (ImportantTextTask task in removedTask)
		{
			task.OnRemove();
			player.myTasks.Remove(task);
			Object.Destroy(task.gameObject);
		}

		var importantTextTask = new GameObject("RoleTask").AddComponent<ImportantTextTask>();
		importantTextTask.transform.SetParent(player.transform, false);

		string addText = playerRole.GetImportantText();
		if (playerGhostRole != null)
		{
			string ghostImportant = playerGhostRole.GetImportantText();
			if (!string.IsNullOrEmpty(ghostImportant))
			{
				addText = $"{addText}\n{playerGhostRole.GetImportantText()}";
			}
		}
		importantTextTask.Text = addText;
		player.myTasks.Insert(0, importantTextTask);

	}
	private static void buttonUpdate(
		PlayerControl player,
		SingleRoleBase playerRole,
		GhostRoleBase playerGhostRole)
	{
		if (!player.AmOwner) { return; }

		bool enable =
			(player.IsKillTimerEnabled || player.ForceKillTimerContinue) &&
			MeetingHud.Instance == null && ExileController.Instance == null;

		killButtonUpdate(player, playerRole, enable);
		ventButtonUpdate(player, playerRole, enable);

		roleAbilityButtonUpdate(playerRole);
		ghostRoleButtonUpdate(playerGhostRole);
	}

	private static void killButtonUpdate(
		PlayerControl player,
		SingleRoleBase role, bool enable)
	{

		bool isImposter = role.IsImpostor();

		HudManager hudManager = HudManager.Instance;

		if (role.CanKill())
		{
			if (enable && !player.Data.IsDead)
			{
				if (!isImposter)
				{
					player.SetKillTimer(player.killTimer - Time.fixedDeltaTime);
				}

				PlayerControl? target = PlayerHeler.GetClosestPlayerInKillRange();

				// Logging.Debug($"TargetAlive?:{target}");

				hudManager.KillButton.SetTarget(target);
				var targetRoleColor = role.GetNameColor();
				PlayerOutLine.SetOutline(target, targetRoleColor);
				hudManager.KillButton.Show();
				hudManager.KillButton.gameObject.SetActive(true);
			}
			else
			{
				hudManager.KillButton.SetDisabled();
			}
		}
		else if (isImposter)
		{
			hudManager.KillButton.SetDisabled();
		}
	}

	private static void roleAbilityButtonUpdate(
		SingleRoleBase role)
	{
		abilityButtonUpdate(role as IRoleAbility);

		var multiAssignRole = role as MultiAssignRoleBase;
		if (multiAssignRole != null)
		{
			abilityButtonUpdate(
				multiAssignRole.AnotherRole as IRoleAbility);
		}
	}

	private static void abilityButtonUpdate(IRoleAbility? abilityRole)
	{
		if (abilityRole != null &&
			abilityRole.Button != null)
		{
			abilityRole.Button.Update();
		}
	}

	private static void ventButtonUpdate(
		PlayerControl player, SingleRoleBase role, bool enable)
	{

		HudManager hudManager = HudManager.Instance;

		if (!role.CanUseVent() || player.Data.IsDead)
		{
			hudManager.ImpostorVentButton.Hide();
			return;
		}

		bool ventButtonShow = enable || player.inVent;
		var ship = ExtremeGameModeManager.Instance.ShipOption;

		if (!role.TryGetVanillaRoleId(out RoleTypes roleId) ||
			VanillaRoleProvider.IsImpostorRole(roleId))
		{
			if (ventButtonShow && ship.IsEnableImpostorVent)
			{
				hudManager.ImpostorVentButton.Show();
			}
			else
			{
				hudManager.ImpostorVentButton.SetDisabled();
			}
		}
		else if (
			roleId is RoleTypes.Engineer &&
			player.Data.Role.Role is RoleTypes.Engineer)
		{
			if (ventButtonShow)
			{
				if (!ship.Vent.EngineerUseImpostorVent)
				{
					hudManager.AbilityButton.Show();
				}
				else
				{
					hudManager.ImpostorVentButton.Show();
					hudManager.AbilityButton.gameObject.SetActive(false);
				}
			}
			else
			{
				hudManager.ImpostorVentButton.SetDisabled();
				hudManager.AbilityButton.SetDisabled();
			}
		}
	}

	private static void ghostRoleButtonUpdate(GhostRoleBase playerGhostRole)
	{
		if (playerGhostRole == null) { return; }

		var abilityButton = HudManager.Instance.AbilityButton;

		switch (PlayerControl.LocalPlayer.Data.Role.Role)
		{
			case RoleTypes.Engineer:
			case RoleTypes.Scientist:
			case RoleTypes.Shapeshifter:
			case RoleTypes.Tracker:
			case RoleTypes.Phantom:
			case RoleTypes.Viper:
			case RoleTypes.Judge:
				abilityButton.Hide();
				break;
			case RoleTypes.Detective:
				abilityButton.Hide();
				HudManager.Instance.SecondaryAbilityButton.Hide();
				break;
			case RoleTypes.CrewmateGhost:
			case RoleTypes.ImpostorGhost:
				if (playerGhostRole.IsVanillaRole() &&
					MeetingHud.Instance == null &&
					ExileController.Instance == null)
				{
					abilityButton.Show();
				}
				else
				{
					abilityButton.Hide();
				}
				break;
			default:
				break;
		}
		playerGhostRole.Button?.Update();
	}
}
