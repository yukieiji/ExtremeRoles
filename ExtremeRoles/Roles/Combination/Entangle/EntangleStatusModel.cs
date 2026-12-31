using ExtremeRoles.Roles.API.Interface.Status;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Entangle;

public sealed class EntangleStatusModel : IStatusModel
{
	public int InitialAbilityCount { get; }
	public float AbilityCoolTime { get; }
	public bool HasAlivePartner { get; private set; }
	public bool HasSwappablePartner { get; private set; }
	public bool IsDeadAbility => !this.HasAlivePartner;

	public EntangleStatusModel(int initialAbilityCount, float abilityCoolTime)
	{
		this.InitialAbilityCount = initialAbilityCount;
		this.AbilityCoolTime = abilityCoolTime;
		this.HasAlivePartner = false;
		this.HasSwappablePartner = false;
	}

	internal void UpdatePartnerStatus(bool hasAlivePartner, bool hasSwappablePartner)
	{
		this.HasAlivePartner = hasAlivePartner;
		this.HasSwappablePartner = hasSwappablePartner;
	}
}
