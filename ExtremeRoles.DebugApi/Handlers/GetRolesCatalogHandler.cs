using System;
using System.Collections.Generic;
using System.Net;

using AmongUs.GameOptions;

using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.Combination;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

internal readonly record struct CatalogRoleDto(int Id, string Name, string Team);
internal readonly record struct CatalogCombRoleDto(byte TypeId, string Name, IReadOnlyList<CatalogRoleDto> Roles);
internal readonly record struct CatalogVanillaRoleDto(byte Id, string Name);

internal readonly record struct RolesCatalogDto(
	IReadOnlyList<CatalogRoleDto> SoloRoles,
	IReadOnlyList<CatalogCombRoleDto> CombinationRoles,
	IReadOnlyList<CatalogVanillaRoleDto> VanillaRoles);

internal sealed class GetRolesCatalogHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => handle;

	private static void handle(HttpListenerContext context)
	{
		var solo = new List<CatalogRoleDto>();
		foreach (KeyValuePair<int, SingleRoleBase> pair in ExtremeRoleManager.NormalRole)
		{
			solo.Add(new CatalogRoleDto(pair.Key, pair.Value.Core.Id.ToString(), pair.Value.Core.Team.ToString()));
		}
		solo.Add(new CatalogRoleDto((int)ExtremeRoleId.Leader, ExtremeRoleId.Leader.ToString(), ExtremeRoleType.Liberal.ToString()));
		solo.Add(new CatalogRoleDto((int)ExtremeRoleId.Dove, ExtremeRoleId.Dove.ToString(), ExtremeRoleType.Liberal.ToString()));
		solo.Add(new CatalogRoleDto((int)ExtremeRoleId.Militant, ExtremeRoleId.Militant.ToString(), ExtremeRoleType.Liberal.ToString()));

		var comb = new List<CatalogCombRoleDto>();
		foreach (KeyValuePair<byte, CombinationRoleManagerBase> pair in ExtremeRoleManager.CombRole)
		{
			var inner = new List<CatalogRoleDto>();
			foreach (MultiAssignRoleBase role in pair.Value.Roles)
			{
				inner.Add(new CatalogRoleDto((int)role.Core.Id, role.Core.Id.ToString(), role.Core.Team.ToString()));
			}
			comb.Add(new CatalogCombRoleDto(pair.Key, ((CombinationRoleType)pair.Key).ToString(), inner));
		}

		var vanilla = new List<CatalogVanillaRoleDto>();
		foreach (RoleTypes roleType in Enum.GetValues<RoleTypes>())
		{
			vanilla.Add(new CatalogVanillaRoleDto((byte)roleType, roleType.ToString()));
		}

		DebugApiResponse.WriteOk(context.Response, new RolesCatalogDto(solo, comb, vanilla));
	}
}
