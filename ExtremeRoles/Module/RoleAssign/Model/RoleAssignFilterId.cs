using ExtremeRoles.GhostRoles;
using ExtremeRoles.Roles;

#nullable enable

namespace ExtremeRoles.Module.RoleAssign.Model;

public readonly record struct RoleAssignFilterId(int Value)
{
	private enum RoleKind : int
	{
		Liberal = 1,
		Normal = 2,
		Combination = 3,
		Ghost = 4,
	}

	private const int kindShift = 24;
	private const int roleIdMask = 0x00FFFFFF;

	public static implicit operator RoleAssignFilterId(ExtremeRoleId roleId)
	{
		RoleKind kind = isLiberalDefault(roleId)
			? RoleKind.Liberal
			: RoleKind.Normal;
		return encode(kind, (int)roleId);
	}

	public static implicit operator RoleAssignFilterId(CombinationRoleType roleId)
	{
		return encode(RoleKind.Combination, (int)roleId);
	}

	public static implicit operator RoleAssignFilterId(ExtremeGhostRoleId roleId)
	{
		return encode(RoleKind.Ghost, (int)roleId);
	}

	public bool TryDecodeNormal(out ExtremeRoleId roleId)
	{
		RoleKind kind = decodeKind(this.Value);
		if (kind is RoleKind.Liberal or RoleKind.Normal)
		{
			roleId = (ExtremeRoleId)(this.Value & roleIdMask);
			return true;
		}

		roleId = default;
		return false;
	}

	public bool TryDecodeCombination(out CombinationRoleType roleId)
	{
		if (decodeKind(this.Value) is RoleKind.Combination)
		{
			roleId = (CombinationRoleType)(this.Value & roleIdMask);
			return true;
		}

		roleId = default;
		return false;
	}

	public bool TryDecodeGhost(out ExtremeGhostRoleId roleId)
	{
		if (decodeKind(this.Value) is RoleKind.Ghost)
		{
			roleId = (ExtremeGhostRoleId)(this.Value & roleIdMask);
			return true;
		}

		roleId = default;
		return false;
	}

	private static bool isLiberalDefault(ExtremeRoleId roleId)
	{
		return roleId is ExtremeRoleId.Leader or ExtremeRoleId.Dove or ExtremeRoleId.Militant;
	}

	private static RoleAssignFilterId encode(RoleKind kind, int rawRoleId)
	{
		return new RoleAssignFilterId(((int)kind << kindShift) | (rawRoleId & roleIdMask));
	}

	private static RoleKind decodeKind(int id)
	{
		return (RoleKind)(id >> kindShift);
	}
}
