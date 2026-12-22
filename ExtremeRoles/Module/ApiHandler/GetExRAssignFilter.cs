using System;
using System.Collections.Generic;
using System.Net;

using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Module.RoleAssign.Model;
using ExtremeRoles.Roles;

namespace ExtremeRoles.Module.ApiHandler;

#nullable enable

public readonly record struct RoleAssignFilterDto(
	IReadOnlyDictionary<Guid, RoleAssignFilterSetDto> FilterSet,
	IReadOnlyList<int> FilterRoleId,
	IReadOnlyDictionary<int, ExtremeRoleId> NormalRoleId,
	IReadOnlyDictionary<int, CombinationRoleType> CombinationId,
	IReadOnlyDictionary<int, ExtremeGhostRoleId> GhostRoleId);
public readonly record struct RoleAssignFilterSetDto(
	int AssignNum,
	IReadOnlyDictionary<int, ExtremeRoleId> FilterNormalId,
	IReadOnlyDictionary<int, CombinationRoleType> FilterCombinationId,
	IReadOnlyDictionary<int, ExtremeGhostRoleId> FilterGhostRoleId);


public sealed class GetExRAssignFilter : IRequestHandler
{
	public Action<HttpListenerContext> Request => this.requestAction;

	private void requestAction(HttpListenerContext context)
	{
		var response = context.Response;

		IRequestHandler.SetStatusOK(response);
		IRequestHandler.SetContentsType(response);
		IRequestHandler.Write(response, getRoleAssignFilter());
	}

	private static RoleAssignFilterDto getRoleAssignFilter()
	{
		var model = RoleAssignFilter.Instance.Model;

		model.Initialize();

		var filterRoleId = new List<int>(model.Id.Count);
		var normalRole = new Dictionary<int, ExtremeRoleId>();
		var combRole = new Dictionary<int, CombinationRoleType>();
		var ghostRole = new Dictionary<int, ExtremeGhostRoleId>();

		foreach (RoleAssignFilterId id in model.Id)
		{
			filterRoleId.Add(id.Value);
			if (id.TryDecodeNormal(out var normalRoleId))
			{
				normalRole[id.Value] = normalRoleId;
			}
			else if (id.TryDecodeCombination(out var combRoleId))
			{
				combRole[id.Value] = combRoleId;
			}
			else if (id.TryDecodeGhost(out var ghostRoleId))
			{
				ghostRole[id.Value] = ghostRoleId;
			}
		}

		return new RoleAssignFilterDto(
			createRoleAssignFilterSetDto(model.FilterSet),
			filterRoleId,
			normalRole,
			combRole,
			ghostRole);
	}

	private static IReadOnlyDictionary<Guid, RoleAssignFilterSetDto> createRoleAssignFilterSetDto(IReadOnlyDictionary<Guid, RoleFilterSetData> filterSet)
	{
		var result = new Dictionary<Guid, RoleAssignFilterSetDto>(filterSet.Count);

		foreach (var (key, item) in filterSet)
		{
			var normalMap = new Dictionary<int, ExtremeRoleId>();
			var combMap = new Dictionary<int, CombinationRoleType>();
			var ghostMap = new Dictionary<int, ExtremeGhostRoleId>();

			foreach (RoleAssignFilterId id in item.RoleIds)
			{
				if (id.TryDecodeNormal(out var normalRoleId))
				{
					normalMap[id.Value] = normalRoleId;
				}
				else if (id.TryDecodeCombination(out var combRoleId))
				{
					combMap[id.Value] = combRoleId;
				}
				else if (id.TryDecodeGhost(out var ghostRoleId))
				{
					ghostMap[id.Value] = ghostRoleId;
				}
			}

			result[key] = new RoleAssignFilterSetDto(item.AssignNum, normalMap, combMap, ghostMap);
		}

		return result;
	}
}
