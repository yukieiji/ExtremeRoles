#nullable enable

namespace ExtremeRoles.Roles.Combination.Entangle;

internal interface IEntangleAbilitySource
{
	bool IsAbilityUse();
	bool UseAbility();
	int GetRemainingCount();
	bool HasAlivePartner();
	float GetCoolDownTimer();
	void SyncSharedCountFromExternal(int newCount);
}
