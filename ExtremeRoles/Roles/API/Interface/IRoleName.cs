#nullable enable

namespace ExtremeRoles.Roles.API.Interface;

// TODO: 現状の実装役職は RoleSpecificInit 時に一度だけ CreateImpCrewPrefix() を付与するのみのため、
// 将来的に RoleCore.Name 側へ統合できれば本インターフェース自体を削減可能。
public interface IRoleName
{
    public string RoleName { get; }
}
