using UnityEngine;

using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.AutoActivator;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Status;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Entangle;

public sealed class EntangleManager : FlexibleCombinationRoleManagerBase
{
	public EntangleManager() : base(
		CombinationRoleType.Entangle,
		new EntangleRole(),
		2,
		false)
	{
	}
}

public sealed class EntangleRole :
	MultiAssignRoleBase,
	IRoleAutoBuildAbility,
	IRoleUpdate,
	IEntangleAbilitySource
{
	public ExtremeAbilityButton? Button { get; set; }

	public override IStatusModel? Status => this.status;

	internal int InitialAbilityCount => this.status is null ? 0 : this.status.InitialAbilityCount;
	internal float AbilityCoolTime => this.status is null ? 0.0f : this.status.AbilityCoolTime;

	private EntangleStatusModel? status;
	private EntangleAbilityHandler? ability;

	public EntangleRole() : base(
		RoleArgs.BuildCrewmate(
			ExtremeRoleId.Entangle,
			ColorPalette.EntangleTurquoise),
		OptionTab.CombinationTab)
	{
	}

	public void CreateAbility()
	{
		EntangleAbilityBehavior behavior = new EntangleAbilityBehavior(
			Tr.GetString("EntangleAbility"),
			UnityObjectLoader.LoadSpriteFromResources(ObjectPath.TestButton),
			this);

		this.Button = new ExtremeAbilityButton(
			behavior,
			new RoleButtonActivator(),
			KeyCode.F);
		this.Button.SetLabelToCrewmate();
		((IRoleAbility)this).RoleAbilityInit();
	}

	public void Update(PlayerControl rolePlayer)
	{
		if (this.ability is null || !GameProgressSystem.IsTaskPhase)
		{
			return;
		}

		this.ability.RefreshPartnerStatus(rolePlayer, this.GameControlId);
		this.ability.SyncButtonTimer(this.Button, this.GameControlId, Time.deltaTime);
	}

	public bool IsAbilityUse()
	{
		return
			this.ability is not null &&
			this.ability.IsAbilityUse(PlayerControl.LocalPlayer, this.GameControlId);
	}

	public bool UseAbility()
	{
		return
			this.ability is not null &&
			this.ability.ExecuteSwap(PlayerControl.LocalPlayer, this.GameControlId);
	}

	public void ResetOnMeetingStart()
	{
	}

	public void ResetOnMeetingEnd(NetworkedPlayerInfo? exiledPlayer = null)
	{
	}

	int IEntangleAbilitySource.GetRemainingCount()
	{
		if (this.ability is null)
		{
			return 0;
		}

		return this.ability.GetRemainingCount(this.GameControlId);
	}

	bool IEntangleAbilitySource.HasAlivePartner()
	{
		if (this.ability is null)
		{
			return false;
		}

		return this.ability.HasAlivePartner(PlayerControl.LocalPlayer, this.GameControlId);
	}

	float IEntangleAbilitySource.GetCoolDownTimer()
	{
		if (this.ability is null)
		{
			return 0.0f;
		}

		return this.ability.GetCoolDownTimer(this.GameControlId);
	}

	void IEntangleAbilitySource.SyncSharedCountFromExternal(int newCount)
	{
		if (this.ability is null)
		{
			return;
		}

		this.ability.SyncSharedCountFromExternal(this.GameControlId, newCount);
	}

	protected override void CreateSpecificOption(AutoParentSetOptionCategoryFactory factory)
	{
		IRoleAbility.CreateAbilityCountOption(factory, 3, 10);
	}

	protected override void RoleSpecificInit()
	{
		var loader = this.Loader;
		int count = loader.GetValue<RoleAbilityCommonOption, int>(
			RoleAbilityCommonOption.AbilityCount);
		float coolTime = loader.GetValue<RoleAbilityCommonOption, float>(
			RoleAbilityCommonOption.AbilityCoolTime);

		EntangleSystem system = EntangleSystem.Get();
		this.status = new EntangleStatusModel(count, coolTime);
		this.ability = new EntangleAbilityHandler(this.status, system);
		this.AbilityClass = this.ability;
	}
}
