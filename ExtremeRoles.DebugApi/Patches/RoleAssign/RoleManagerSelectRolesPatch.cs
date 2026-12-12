using System;
using System.Collections.Generic;
using System.Linq;

using AmongUs.GameOptions;
using BepInEx.Logging;
using HarmonyLib;
using InnerNet;
using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.Extension.Player;
using ExtremeRoles.GameMode;
using ExtremeRoles.Performance.Il2Cpp;

namespace ExtremeRoles.DebugApi.Patches.RoleAssign;

#nullable enable

[HarmonyPatch(typeof(RoleManager), nameof(RoleManager.SelectRoles))]
public static class RoleManagerSelectRolesPatch
{
	[HarmonyPrefix]
	[HarmonyPriority(Priority.High)]
	public static bool Prefix()
	{
		RoleReservationStore store = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<RoleReservationStore>();
		RoleReservationConfig? config = store.Get();
		if (config is null || config.Assignments.Count == 0)
		{
			return true;
		}

		var logger = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<ManualLogSource>();
		logger.LogInfo($"Applying {config.Assignments.Count} role reservation(s) in RoleManager.SelectRoles.");

		if (ExtremeGameModeManager.Instance.EnableXion)
		{
			PlayerControl localPlayer = PlayerControl.LocalPlayer;
			if (localPlayer != null)
			{
				localPlayer.RpcSetRole(RoleTypes.Crewmate);
				localPlayer.Data.IsDead = true;
			}
		}

		var client = AmongUsClient.Instance.allClients;
		ClientData[] allPlayerArray;
		lock (client)
		{
			allPlayerArray = [.. client.GetFastEnumerator()];
		}

		var allPlayers = allPlayerArray
			.Where(c => !(c == null || c.Character.IsInValid()))
			.OrderBy(c => c.Id)
			.Select(c => c.Character.Data)
			.ToList();

		foreach (var npd in GameData.Instance.AllPlayers.GetFastEnumerator())
		{
			if (npd.Object != null && npd.Object.isDummy)
			{
				allPlayers.Add(npd);
			}
		}

		var reservedMap = config.Assignments.ToDictionary(x => x.PlayerId);
		var remainingPlayers = new Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo>();
		int reservedImpostors = 0;

		foreach (NetworkedPlayerInfo playerInfo in allPlayers)
		{
			if (reservedMap.TryGetValue(playerInfo.PlayerId, out RoleReservationEntry entry) &&
				playerInfo.Object != null)
			{
				RoleTypes roleType = (RoleTypes)RoleReservationStore.ResolveRequiredVanillaRole(entry);
				playerInfo.Object.RpcSetRole(roleType);
				if (roleType is RoleTypes.Impostor or RoleTypes.Shapeshifter or RoleTypes.Phantom or RoleTypes.Viper)
				{
					reservedImpostors++;
				}
			}
			else
			{
				remainingPlayers.Add(playerInfo);
			}
		}

		IGameOptions currentGameOptions = GameOptionsManager.Instance.CurrentGameOptions;
		int maxRoleNum = allPlayers.Count;
		int targetImpostors =
			ExtremeGameModeManager.Instance.RoleSelector.IsAdjustImpostorNum
				? currentGameOptions.GetAdjustedNumImpostors(maxRoleNum)
				: Math.Clamp(currentGameOptions.NumImpostors, 0, maxRoleNum);

		int remainingImpostors = Math.Max(0, targetImpostors - reservedImpostors);

		var logicRoleSelection = GameManager.Instance.LogicRoleSelection;
		logicRoleSelection.AssignRolesForTeam(
			remainingPlayers,
			currentGameOptions,
			RoleTeamTypes.Impostor,
			remainingImpostors,
			Helper.Unity.CreateNullAble(RoleTypes.Impostor));
		logicRoleSelection.AssignRolesForTeam(
			remainingPlayers,
			currentGameOptions,
			RoleTeamTypes.Crewmate,
			int.MaxValue,
			Helper.Unity.CreateNullAble(RoleTypes.Crewmate));

		return false;
	}
}
