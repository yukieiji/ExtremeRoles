using System;

using UnityEngine;

using ExtremeRoles.Roles;
using ExtremeRoles.GhostRoles;
using ExtremeRoles.Module.RoleAssign.Model;

namespace ExtremeRoles.Module.RoleAssign.Update;

public static class RoleAssignFilterModelUpdater
{
	public static void AddFilter(RoleAssignFilterModel model, Guid id)
	{
		model.FilterSet.Add(id, new RoleFilterSetData());
	}

	public static bool AddRoleData(
		RoleAssignFilterModel model, Guid targetFilter, RoleAssignFilterId id)
	{
		var filter = model.FilterSet[targetFilter];
		bool result = filter.RoleIds.Add(id);

		if (result)
		{
			updateConfigValue(model);
		}
		else
		{
			Helper.Logging.Error("Cant Add Role");
		}
		return result;
	}

	public static void RemoveFilterRole(
		RoleAssignFilterModel model, Guid targetFilter, RoleAssignFilterId id)
	{
		var filter = model.FilterSet[targetFilter];
		filter.RoleIds.Remove(id);

		updateConfigValue(model);
	}

	public static void IncreaseFilterAssignNum(RoleAssignFilterModel model, Guid targetFilter)
	{
		var filter = model.FilterSet[targetFilter];
		int curNum = filter.AssignNum;
		filter.AssignNum = Mathf.Clamp(curNum + 1, 1, int.MaxValue);

		if (filter.RoleIds.Count > 0)
		{
			updateConfigValue(model);
		}
	}

	public static void DecreaseFilterAssignNum(RoleAssignFilterModel model, Guid targetFilter)
	{
		var filter = model.FilterSet[targetFilter];
		int curNum = filter.AssignNum;
		filter.AssignNum = Mathf.Clamp(curNum - 1, 1, int.MaxValue);

		if (filter.RoleIds.Count > 0)
		{
			updateConfigValue(model);
		}
	}

	public static void RemoveFilter(RoleAssignFilterModel model, Guid targetFilter)
	{
		model.FilterSet.Remove(targetFilter);

		updateConfigValue(model);
	}

	public static void ResetFilter(RoleAssignFilterModel model, Guid targetFilter)
	{
		var filter = model.FilterSet[targetFilter];
		filter.RoleIds.Clear();

		updateConfigValue(model);
	}

	private static void updateConfigValue(RoleAssignFilterModel model)
	{
		model.Config.Value = model.SerializeToString();
	}
}
