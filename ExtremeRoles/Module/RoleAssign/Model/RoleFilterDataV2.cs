using System.Collections.Generic;
using System.Runtime.Serialization;

using ExtremeRoles.GhostRoles;
using ExtremeRoles.Roles;

#nullable enable

namespace ExtremeRoles.Module.RoleAssign.Model;

[DataContract]
public sealed class RoleFilterDataV2
{
	[DataMember]
	public int AssignNum { get; set; } = 1;

	[DataMember]
	public HashSet<ExtremeRoleId> FilterNormalId { get; set; } = new HashSet<ExtremeRoleId>();

	[DataMember]
	public HashSet<CombinationRoleType> FilterCombinationId { get; set; } = new HashSet<CombinationRoleType>();

	[DataMember]
	public HashSet<ExtremeGhostRoleId> FilterGhostRole { get; set; } = new HashSet<ExtremeGhostRoleId>();
}
