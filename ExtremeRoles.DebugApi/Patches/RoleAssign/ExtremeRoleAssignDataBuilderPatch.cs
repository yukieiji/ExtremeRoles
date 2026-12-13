using System.Collections.Generic;
using System.Linq;

using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using Microsoft.Extensions.DependencyInjection;

using ExtremeRoles.DebugApi.RoleAssignment;
using ExtremeRoles.DebugApi.State;
using ExtremeRoles.GameMode;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Performance.Il2Cpp;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;

namespace ExtremeRoles.DebugApi.Patches.RoleAssign;

#nullable enable

internal sealed class ExtremeRoleAssignDataBuilderPatchBody(
	IRoleReservationStore store,
	IDebugApiLogger logger)
{
	private readonly IRoleReservationStore store = store;
	private readonly IDebugApiLogger logger = logger;

	public bool Prefix(ref IReadOnlyList<IPlayerToExRoleAssignData> __result)
	{
		if (AmongUsClient.Instance == null ||
			AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started ||
			GameData.Instance == null)
		{
			return true;
		}

		RoleReservationConfig? config = this.store.Get();
		if (config is null || config.Assignments.Count == 0)
		{
			return true;
		}

		var playerVanillaRoles = new Dictionary<byte, byte>();
		foreach (NetworkedPlayerInfo playerInfo in GameData.Instance.AllPlayers.GetFastEnumerator())
		{
			if (playerInfo != null && playerInfo.Role != null)
			{
				playerVanillaRoles[playerInfo.PlayerId] = (byte)playerInfo.Role.Role;
			}
		}

		int impNum = playerVanillaRoles.Values.Count(
			r => VanillaRoleProvider.IsImpostorRole((RoleTypes)r));

		var useGhostCombRole = new List<(CombinationRoleType, GhostAndAliveCombinationRoleManagerBase)>();
		foreach (byte combType in config.Assignments
			.Where(x => x.CombinationType.HasValue)
			.Select(x => x.CombinationType!.Value)
			.Distinct())
		{
			if (ExtremeRoleManager.CombRole.TryGetValue(combType, out CombinationRoleManagerBase? manager))
			{
				manager.AssignSetUpInit(impNum);
				if (manager is GhostAndAliveCombinationRoleManagerBase ghostComb)
				{
					useGhostCombRole.Add(((CombinationRoleType)combType, ghostComb));
				}
			}
		}

		GhostRoleSpawnDataManager.Instance.Create(useGhostCombRole);

		byte? xionPlayerId = ExtremeGameModeManager.Instance.EnableXion && PlayerControl.LocalPlayer != null
			? PlayerControl.LocalPlayer.PlayerId
			: null;

		RoleReservationBuildResult buildResult = RoleReservationMerger.Build(
			config,
			playerVanillaRoles,
			xionPlayerId,
			(int)ExtremeRoleId.Xion);

		if (buildResult.FallbackPlayerIds.Count > 0)
		{
			this.logger.LogWarning(
				$"Role reservation did not cover all players; fell back to vanilla for playerId(s): {string.Join(", ", buildResult.FallbackPlayerIds)}");
		}

		var converted = new List<IPlayerToExRoleAssignData>(buildResult.Records.Count);
		foreach (RoleAssignRecord record in buildResult.Records)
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
		this.logger.LogInfo(
			$"Built ExR role assignments from reservation: total={converted.Count}, clearAfterAssign={config.ClearAfterAssign}");

		if (config.ClearAfterAssign)
		{
			this.store.Clear();
		}

		return false;
	}
}

[HarmonyPatch(typeof(ExtremeRoleAssignDataBuilder), nameof(ExtremeRoleAssignDataBuilder.Build))]
internal static class ExtremeRoleAssignDataBuilderPatch
{
	private static ExtremeRoleAssignDataBuilderPatchBody? body;

	private static ExtremeRoleAssignDataBuilderPatchBody Body =>
		body ??= ExtremeRolesDebugApiPlugin.Instance.Provider.GetRequiredService<ExtremeRoleAssignDataBuilderPatchBody>();

	[HarmonyPrefix]
	public static bool Prefix(ref IReadOnlyList<IPlayerToExRoleAssignData> __result)
	{
		return Body.Prefix(ref __result);
	}
}
