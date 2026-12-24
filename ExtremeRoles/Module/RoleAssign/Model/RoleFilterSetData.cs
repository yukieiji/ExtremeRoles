using System.Collections.Generic;

#nullable enable

namespace ExtremeRoles.Module.RoleAssign.Model;

public sealed class RoleFilterSetData
{
	public int AssignNum { get; set; } = 1;
	public HashSet<RoleAssignFilterId> RoleIds { get; }

	public RoleFilterSetData()
	{
		this.RoleIds = [];
	}

	public RoleFilterSetData(RoleFilterDataV2 dto)
	{
		this.AssignNum = dto.AssignNum;

		var ids = new HashSet<RoleAssignFilterId>();
		if (dto.FilterNormalId is not null)
		{
			foreach (var roleId in dto.FilterNormalId)
			{
				ids.Add(roleId);
			}
		}
		if (dto.FilterCombinationId is not null)
		{
			foreach (var roleId in dto.FilterCombinationId)
			{
				ids.Add(roleId);
			}
		}
		if (dto.FilterGhostRole is not null)
		{
			foreach (var roleId in dto.FilterGhostRole)
			{
				ids.Add(roleId);
			}
		}

		this.RoleIds = ids;
	}

	public RoleFilterSetData(RoleFilterData legacyModel)
	{
		this.AssignNum = legacyModel.AssignNum;

		var ids = new HashSet<RoleAssignFilterId>();
		if (legacyModel.FilterNormalId is not null)
		{
			foreach (var roleId in legacyModel.FilterNormalId.Values)
			{
				ids.Add(roleId);
			}
		}
		if (legacyModel.FilterCombinationId is not null)
		{
			foreach (var roleId in legacyModel.FilterCombinationId.Values)
			{
				ids.Add(roleId);
			}
		}
		if (legacyModel.FilterGhostRole is not null)
		{
			foreach (var roleId in legacyModel.FilterGhostRole.Values)
			{
				ids.Add(roleId);
			}
		}
		this.RoleIds = ids;
	}

	public RoleFilterDataV2 ToDto()
	{
		var dto = new RoleFilterDataV2()
		{
			AssignNum = this.AssignNum,
		};

		foreach (var id in this.RoleIds)
		{
			if (id.TryDecodeNormal(out var normalRoleId))
			{
				dto.FilterNormalId.Add(normalRoleId);
			}
			else if (id.TryDecodeCombination(out var combRoleId))
			{
				dto.FilterCombinationId.Add(combRoleId);
			}
			else if (id.TryDecodeGhost(out var ghostRoleId))
			{
				dto.FilterGhostRole.Add(ghostRoleId);
			}
		}

		return dto;
	}
}
