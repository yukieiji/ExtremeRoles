using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.Combination.Entangle;

#nullable enable

namespace ExtremeRoles.UnitTest.Roles.Combination.Entangle;

internal static class EntangleTestHelper
{
	public static EntangleRole CreateInitializedRole(
		RoleTestContext context,
		int controlId,
		int count,
		float coolTime)
	{
		EntangleManager manager = new EntangleManager();
		manager.CreateRoleAllOption();
		EntangleRole role = (EntangleRole)manager.BaseRole.Clone();
		if (count >= 1)
		{
			context.SetOptionSelection(manager.Loader, RoleAbilityCommonOption.AbilityCount, count - 1);
		}
		context.SetOptionSelection(
			manager.Loader,
			RoleAbilityCommonOption.AbilityCoolTime,
			(int)((coolTime - 0.5f) / 0.5f));
		role.Initialize();
		role.SetControlId(controlId);
		return role;
	}
}
