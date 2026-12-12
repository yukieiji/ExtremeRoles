using System.Collections.Generic;
using System.Linq;

using BepInEx.Logging;
using HarmonyLib;
using InnerNet;
using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Performance.Il2Cpp;
using ExtremeRoles.Roles;

namespace ExtremeRoles.DebugApi.Patches.RoleAssign;

#nullable enable

[HarmonyPatch(typeof(ExtremeRoleAssignDataBuilder), nameof(ExtremeRoleAssignDataBuilder.Build))]
public static class ExtremeRoleAssignDataBuilderPatch
{
	[HarmonyPostfix]
	public static void Postfix(ref IReadOnlyList<IPlayerToExRoleAssignData> __result)
	{
		if (AmongUsClient.Instance == null ||
			AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started ||
			GameData.Instance == null)
		{
			return;
		}

		RoleReservationStore store = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<RoleReservationStore>();
		RoleReservationConfig? config = store.Get();
		if (config is null || config.Assignments.Count == 0)
		{
			return;
		}

		var baseRecords = new List<RoleAssignRecord>(__result.Count);
		foreach (IPlayerToExRoleAssignData item in __result)
		{
			if (item is PlayerToCombRoleAssignData comb)
			{
				baseRecords.Add(new RoleAssignRecord(
					comb.PlayerId,
					true,
					comb.RoleId,
					comb.ControlId,
					comb.CombTypeId,
					comb.AmongUsRoleId));
			}
			else
			{
				baseRecords.Add(new RoleAssignRecord(
					item.PlayerId,
					false,
					item.RoleId,
					item.ControlId,
					0,
					0));
			}
		}

		var playerVanillaRoles = new Dictionary<byte, byte>();
		foreach (NetworkedPlayerInfo playerInfo in GameData.Instance.AllPlayers.GetFastEnumerator())
		{
			if (playerInfo != null && playerInfo.Role != null)
			{
				playerVanillaRoles[playerInfo.PlayerId] = (byte)playerInfo.Role.Role;
			}
		}

		int impNum = playerVanillaRoles.Values.Count(r => r == (byte)AmongUs.GameOptions.RoleTypes.Impostor);
		foreach (byte combType in config.Assignments
			.Where(x => x.CombinationType.HasValue)
			.Select(x => x.CombinationType!.Value)
			.Distinct())
		{
			if (ExtremeRoleManager.CombRole.TryGetValue(combType, out var manager))
			{
				manager.AssignSetUpInit(impNum);
			}
		}

		IReadOnlyList<RoleAssignRecord> merged = RoleReservationMerger.Merge(
			baseRecords,
			config,
			playerVanillaRoles);

		var converted = new List<IPlayerToExRoleAssignData>(merged.Count);
		foreach (RoleAssignRecord record in merged)
		{
			if (record.IsCombination)
			{
				converted.Add(new PlayerToCombRoleAssignData(
					record.PlayerId,
					record.RoleId,
					record.CombTypeId,
					record.ControlId,
					record.AmongUsRoleId));
			}
			else
			{
				converted.Add(new PlayerToSingleRoleAssignData(
					record.PlayerId,
					record.RoleId,
					record.ControlId));
			}
		}

		__result = converted;

		var logger = ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<ManualLogSource>();
		logger.LogInfo($"Merged ExR role assignments: total={converted.Count}, clearAfterAssign={config.ClearAfterAssign}");

		if (config.ClearAfterAssign)
		{
			store.Clear();
		}
	}
}
