using System;

using TMPro;
using UnityEngine;

using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.SystemType;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Entangle;

public sealed class EntangleAbilityBehavior : BehaviorBase, ICountBehavior, IHideLogic
{
	public int AbilityCount { get; private set; }

	private readonly IEntangleAbilitySource source;

	private TextMeshPro? abilityCountText = null;
	private string buttonTextFormat = ICountBehavior.DefaultButtonCountText;

	internal EntangleAbilityBehavior(
		string text,
		Sprite img,
		IEntangleAbilitySource source) : base(text, img)
	{
		this.source = source;
	}

	public override void Initialize(ActionButton button)
	{
		this.abilityCountText = ICountBehavior.CreateCountText(button);
		updateAbilityCountText();
	}

	public override void AbilityOff()
	{
	}

	public override void ForceAbilityOff()
	{
	}

	public override bool IsUse()
	{
		return this.AbilityCount > 0 && this.source.IsAbilityUse();
	}

	public override bool TryUseAbility(
		float timer,
		AbilityState curState,
		out AbilityState newState)
	{
		newState = curState;
		syncAbilityCount();

		if (timer > 0.0f ||
			curState != AbilityState.Ready ||
			this.AbilityCount <= 0 ||
			this.source.GetCoolDownTimer() > 0.0f)
		{
			return false;
		}

		if (!this.source.UseAbility())
		{
			return false;
		}

		syncAbilityCount();
		if (this.AbilityCount <= 0)
		{
			newState = AbilityState.None;
		}
		else if (this.source.GetCoolDownTimer() > 0.0f)
		{
			newState = AbilityState.CoolDown;
		}
		else
		{
			newState = curState;
		}
		return true;
	}

	public override AbilityState Update(AbilityState curState)
	{
		syncAbilityCount();

		if (this.AbilityCount <= 0)
		{
			return AbilityState.None;
		}

		if (!this.source.HasAlivePartner())
		{
			return AbilityState.Stop;
		}

		if (this.source.GetCoolDownTimer() > 0.0f)
		{
			return AbilityState.CoolDown;
		}

		return AbilityState.Ready;
	}

	public void SetAbilityCount(int newAbilityNum)
	{
		int clamped = Math.Max(0, newAbilityNum);
		this.AbilityCount = clamped;
		updateAbilityCountText();

		if (GameProgressSystem.IsTaskPhase)
		{
			this.source.SyncSharedCountFromExternal(clamped);
		}
	}

	public void SetButtonTextFormat(string newTextFormat)
	{
		this.buttonTextFormat = newTextFormat;
		updateAbilityCountText();
	}

	public void Hide()
	{
		if (this.abilityCountText != null)
		{
			this.abilityCountText.gameObject.SetActive(false);
		}
	}

	public void Show()
	{
		if (this.abilityCountText != null)
		{
			this.abilityCountText.gameObject.SetActive(true);
		}
	}

	private void syncAbilityCount()
	{
		int sharedCount = Math.Max(0, this.source.GetRemainingCount());
		if (this.AbilityCount != sharedCount)
		{
			this.AbilityCount = sharedCount;
			updateAbilityCountText();
		}
	}

	private void updateAbilityCountText()
	{
		if (this.abilityCountText == null)
		{
			return;
		}

		this.abilityCountText.text = Tr.GetString(
			this.buttonTextFormat,
			this.AbilityCount);
	}
}
