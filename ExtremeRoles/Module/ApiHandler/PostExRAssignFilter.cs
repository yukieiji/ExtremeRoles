using System;
using System.Net;

using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.RoleAssign;
using ExtremeRoles.Module.RoleAssign.Model;
using ExtremeRoles.Module.RoleAssign.Update;


namespace ExtremeRoles.Module.ApiHandler;

#nullable enable

public enum PostExRAssignOps
{
	FilterNewAdd,
	FilterRoleAdd,
	FilterAssignNumIncrease,
	FilterAssignNumDecrease,
	FilterRoleDelete,
	FilterDelete,
}

public readonly record struct DeltRoleAssignFilter(PostExRAssignOps Op, Guid FilterId, int? MapRoleId);

public sealed class PostExRAssignFilter : IRequestHandler
{
	public Action<HttpListenerContext> Request => this.requestAction;

	private void requestAction(HttpListenerContext context)
	{
		var response = context.Response;

		if (AmongUsClient.Instance == null ||
			!AmongUsClient.Instance.AmHost ||
			LobbyBehaviour.Instance == null ||
			GameManager.Instance == null ||
			GameOptionsManager.Instance == null ||
			GameOptionsManager.Instance.currentGameOptions == null ||
			GameOptionsManager.Instance.gameOptionsFactory == null)
		{
			IRequestHandler.SetStatusNG(response);
			response.Close();
			return;
		}

		var delta = IRequestHandler.DeserializeJson<DeltRoleAssignFilter>(context.Request);
		var filter = RoleAssignFilter.Instance;

		filter.Model.Initialize();
		switch (delta.Op)
		{
			case PostExRAssignOps.FilterNewAdd:
				if (filter.Model.FilterSet.ContainsKey(delta.FilterId))
				{
					IRequestHandler.SetStatusNG(response);
					response.Close();
					return;
				}
				RoleAssignFilterModelUpdater.AddFilter(filter.Model, delta.FilterId);
				break;
			case PostExRAssignOps.FilterRoleAdd:
				if (!(filter.Model.FilterSet.ContainsKey(delta.FilterId) && 
					delta.MapRoleId.HasValue && 
					tryAddFilterSetRole(delta.FilterId, delta.MapRoleId.Value)))
				{
					IRequestHandler.SetStatusNG(response);
					response.Close();
					return;
				}
				break;
			case PostExRAssignOps.FilterAssignNumIncrease:
				if (!filter.Model.FilterSet.ContainsKey(delta.FilterId))
				{
					IRequestHandler.SetStatusNG(response);
					response.Close();
					return;
				}
				RoleAssignFilterModelUpdater.IncreaseFilterAssignNum(filter.Model, delta.FilterId);
				break;
			case PostExRAssignOps.FilterAssignNumDecrease:
				if (!filter.Model.FilterSet.ContainsKey(delta.FilterId))
				{
					IRequestHandler.SetStatusNG(response);
					response.Close();
					return;
				}
				RoleAssignFilterModelUpdater.DecreaseFilterAssignNum(filter.Model, delta.FilterId);
				break;
			case PostExRAssignOps.FilterRoleDelete:
				if (!(filter.Model.FilterSet.ContainsKey(delta.FilterId) &&
					delta.MapRoleId.HasValue &&
					tryRemoveFilterSetRole(delta.FilterId, delta.MapRoleId.Value)))
				{
					IRequestHandler.SetStatusNG(response);
					response.Close();
					return;
				}
				break;
			case PostExRAssignOps.FilterDelete:
				if (!filter.Model.FilterSet.ContainsKey(delta.FilterId))
				{
					IRequestHandler.SetStatusNG(response);
					response.Close();
					return;
				}
				RoleAssignFilterModelUpdater.RemoveFilter(filter.Model, delta.FilterId);
				break;
			default:
				IRequestHandler.SetStatusNG(response);
				response.Close();
				return;
		}
		
		filter.UpdateUi();

		IRequestHandler.SetStatusOK(response);
		response.Close();
	}
	private static bool tryAddFilterSetRole(Guid filterId, int id)
	{
		var model = RoleAssignFilter.Instance.Model;
		var filterRoleId = new RoleAssignFilterId(id);
		if (!model.Id.Contains(filterRoleId))
		{
			return false;
		}

		return RoleAssignFilterModelUpdater.AddRoleData(model, filterId, filterRoleId);
	}

	private static bool tryRemoveFilterSetRole(Guid filterId, int id)
	{
		var model = RoleAssignFilter.Instance.Model;
		var filterRoleId = new RoleAssignFilterId(id);
		if (!model.FilterSet[filterId].RoleIds.Contains(filterRoleId))
		{
			return false;
		}

		RoleAssignFilterModelUpdater.RemoveFilterRole(model, filterId, filterRoleId);
		return true;
	}
}
