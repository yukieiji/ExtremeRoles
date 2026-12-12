using System;
using System.Collections.Generic;
using System.Net;

using AmongUs.GameOptions;

using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;

namespace ExtremeRoles.DebugApi.Handlers;

#nullable enable

public readonly record struct CatalogRoleDto(int Id, string Name, string Team);
public readonly record struct CatalogCombRoleDto(byte TypeId, string Name, IReadOnlyList<CatalogRoleDto> Roles);
public readonly record struct CatalogVanillaRoleDto(byte Id, string Name);

public readonly record struct RolesCatalogDto(
	IReadOnlyList<CatalogRoleDto> SoloRoles,
	IReadOnlyList<CatalogCombRoleDto> CombinationRoles,
	IReadOnlyList<CatalogVanillaRoleDto> VanillaRoles);

public sealed class GetRolesCatalogHandler : IRequestHandler
{
	public Action<HttpListenerContext> Request => Handle;

	private static void Handle(HttpListenerContext context)
	{
		var solo = new List<CatalogRoleDto>();
		foreach (var (roleId, role) in ExtremeRoleManager.NormalRole)
		{
			solo.Add(new CatalogRoleDto(roleId, role.Core.Id.ToString(), role.Core.Team.ToString()));
		}

		var comb = new List<CatalogCombRoleDto>();
		foreach (var (typeId, manager) in ExtremeRoleManager.CombRole)
		{
			var inner = new List<CatalogRoleDto>();
			foreach (MultiAssignRoleBase role in manager.Roles)
			{
				inner.Add(new CatalogRoleDto((int)role.Core.Id, role.Core.Id.ToString(), role.Core.Team.ToString()));
			}
			comb.Add(new CatalogCombRoleDto(typeId, ((CombinationRoleType)typeId).ToString(), inner));
		}

		var vanilla = new List<CatalogVanillaRoleDto>();
		foreach (RoleTypes roleType in Enum.GetValues<RoleTypes>())
		{
			vanilla.Add(new CatalogVanillaRoleDto((byte)roleType, roleType.ToString()));
		}

		DebugApiResponse.WriteOk(context.Response, new RolesCatalogDto(solo, comb, vanilla));
	}
}
