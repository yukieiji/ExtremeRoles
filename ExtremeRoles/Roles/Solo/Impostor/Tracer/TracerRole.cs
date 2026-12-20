using System;

using UnityEngine;

using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.CustomOption.Factory;
using ExtremeRoles.Module.SystemType;
using ExtremeRoles.Resources;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Status;

#nullable enable

namespace ExtremeRoles.Roles.Solo.Impostor.Tracer;

public sealed class TracerRole : SingleRoleBase, IRoleMeetingButtonAbility, IRoleAutoBuildAbility, ITryKillTo, IRoleUpdate
{
	public ExtremeAbilityButton? Button { get; set; }
	public override IStatusModel? Status => this.status;

	public TracerAbility? TracerAbility { get; private set; }

	private TracerStatus? status;

	private PlayerControl? target;

	public Sprite AbilityImage => UnityObjectLoader.LoadFromResources(ExtremeRoleId.Tracer);

	public enum Option
	{
		OnMeetingAbility,
		Range,
		KillCoolPenalty,
		EffectOnAdmin,
	}

	public TracerRole() : base(
		RoleArgs.BuildImpostor(
			ExtremeRoleId.Tracer))
	{ }

	public void CreateAbility()
	{
		this.CreateAbilityCountButton(
			"HereticAbility", UnityObjectLoader.LoadFromResources(ExtremeRoleId.Tracer));
	}

	public bool IsAbilityUse()
		=> this.status is not null &&
			Player.TryGetClosestPlayerInRange(
				this,
				this.status.Range,
				out this.target) &&
			this.target != null && 
			!this.status.IsTargetPlayer(this.target.PlayerId);

	public void ResetOnMeetingEnd(NetworkedPlayerInfo? exiledPlayer = null)
	{
		return;
	}

	public void ResetOnMeetingStart()
	{
		this.status?.Reset();
		this.TracerAbility?.SetActive(false);
	}

	public void Update(PlayerControl rolePlayer)
	{
		if (GameProgressSystem.IsTaskPhase)
		{
			this.TracerAbility?.Update(rolePlayer);
		}
	}

	public bool UseAbility()
	{
		if (this.status is null ||
			this.target == null)
		{
			return false;
		}
		this.status.AddTargetPlayer(this.target);
		return true;
	}

	public override string GetRolePlayerNameTag(SingleRoleBase targetRole, byte targetPlayerId)
	{
		if (this.status is not null &&
			this.status.IsTargetPlayer(targetPlayerId))
		{
			return Design.ColoredString(Palette.ImpostorRed, " ×");
		}
		return base.GetRolePlayerNameTag(targetRole, targetPlayerId);
	}

	protected override void CreateSpecificOption(
		AutoParentSetOptionCategoryFactory factory)
	{
		factory.CreateBoolOption(Option.OnMeetingAbility, true);
		IRoleAbility.CreateAbilityCountOption(factory, 2, 15);
		factory.CreateFloatOption(Option.Range, 0.7f, 0.1f, 5.0f, 0.1f);
		factory.CreateBoolOption(Option.EffectOnAdmin, true);
		factory.CreateFloatOption(Option.KillCoolPenalty, 2.0f, 0.0f, 10.0f, 0.5f);
	}

	protected override void RoleSpecificInit()
	{
		this.target = null;
		var loader = this.Loader;
		this.status = new TracerStatus(
			loader.GetValue<Option, float>(Option.Range),
			loader.GetValue<Option, bool>(Option.OnMeetingAbility),
			loader.GetValue<Option, float>(Option.KillCoolPenalty),
			loader.GetValue<Option, bool>(Option.EffectOnAdmin));
		this.TracerAbility = new TracerAbility(this.status);
		this.AbilityClass = this.TracerAbility;
	}

	public bool IsBlockMeetingButtonAbility(PlayerVoteArea instance)
		=> this.status is null ||
			!this.status.UseMeetingButton ||
			this.Button is null ||
			this.Button.Behavior is not ICountBehavior countBehavior ||
			countBehavior.AbilityCount <= 0 ||
			this.status.IsTargetPlayer(instance.PlayerId);

	public void ButtonMod(PlayerVoteArea instance, UiElement abilityButton)
		=> IRoleMeetingButtonAbility.DefaultButtonMod(instance, abilityButton, "hereticKillTarget");

	public Action CreateAbilityAction(PlayerVoteArea instance)
		=> () =>
		{
			if (instance.AmDead ||
				this.status is null ||
				!this.status.UseMeetingButton ||
				this.Button is null ||
				this.Button.Behavior is not ICountBehavior countBehavior ||
				countBehavior.AbilityCount <= 0 ||
				this.status.IsTargetPlayer(instance.PlayerId))
			{
				return;
			}

			// 能力を使うので使用回数を減らす
			this.status.AddTargetPlayer(instance.PlayerId);
			countBehavior.SetAbilityCount(countBehavior.AbilityCount - 1);
		};

	public bool TryRolePlayerKillTo(PlayerControl rolePlayer, PlayerControl targetPlayer)
	{
		if (this.status is not null &&
			this.status.IsTargetPlayer(targetPlayer.PlayerId))
		{
			this.status.AddOffset();
		}
		return true;
	}

	public Sprite AbilityImage => UnityObjectLoader.LoadSpriteFromResources(ObjectPath.TestButton);
}
