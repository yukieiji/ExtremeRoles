using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

using UnityEngine;

using ExtremeRoles.Extension.Player;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.Ability.Behavior.Interface;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface;
using ExtremeRoles.Roles.API.Interface.Ability;
using ExtremeRoles.Roles.API.Interface.Status;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Broker;

public sealed class BrokerAbilityHandler(BrokerStatusModel status) : IAbility
{
	public const float MinCooldown = 0.1f;

	private readonly BrokerStatusModel status = status;

	public bool TryFindTarget(
		int gameControlId,
		PlayerControl sourcePlayer,
		SingleRoleBase role,
		[NotNullWhen(true)] out PlayerControl? target)
	{
		if (sourcePlayer == null)
		{
			target = null;
			return false;
		}

		List<PlayerControl> candidates = Player.GetAllPlayerInRange(
			sourcePlayer,
			role,
			this.status.Config.WantedRange);

		foreach (PlayerControl candidate in candidates)
		{
			if (candidate == null ||
				this.status.IsCurrentTarget(gameControlId, candidate.PlayerId))
			{
				continue;
			}

			target = candidate;
			return true;
		}

		target = null;
		return false;
	}

	public bool ExecuteWanted(
		int gameControlId,
		PlayerControl assigner,
		PlayerControl target)
	{
		if (assigner.IsInValid() ||
			target.IsInValid() ||
			this.status.IsCurrentTarget(gameControlId, target.PlayerId))
		{
			return false;
		}

		// 偽インポスター除外が有効な場合は空振りとし、使用回数のみ消費する。
		if (this.status.Config.IsExcludeFakeImpostor &&
			ExtremeRoleManager.TryGetRole(target.PlayerId, out SingleRoleBase? targetRole) &&
			targetRole.Status is IFakeImpostorStatus fakeStatus &&
			fakeStatus.IsFakeImpostor)
		{
			return true;
		}

		this.status.RequestSetTarget(gameControlId, target.PlayerId);
		return true;
	}

	public bool OnMurderPlayer(
		int gameControlId,
		PlayerControl localPlayer,
		PlayerControl killer,
		PlayerControl target)
	{
		if (localPlayer == null || killer == null || target == null)
		{
			return false;
		}

		if (!this.status.TryGetCurrentTarget(gameControlId, out BrokerSystem.WantedTarget currentTarget) ||
			currentTarget.TargetPlayerId != target.PlayerId)
		{
			return false;
		}

		if (killer.PlayerId == localPlayer.PlayerId &&
			currentTarget.AssignerPlayerId != killer.PlayerId)
		{
			applyKillBonus(localPlayer, this.status.Config);
		}

		this.status.RequestClearTarget(gameControlId);
		return true;
	}

	public bool OnMeetingEnd(int gameControlId, NetworkedPlayerInfo? exiledPlayer)
	{
		if (!this.status.TryGetCurrentTarget(gameControlId, out BrokerSystem.WantedTarget currentTarget))
		{
			return false;
		}

		if (exiledPlayer != null && exiledPlayer.PlayerId == currentTarget.TargetPlayerId)
		{
			this.status.RequestClearTarget(gameControlId);
			return true;
		}

		if (!Player.TryGetPlayerControl(currentTarget.TargetPlayerId, out PlayerControl? targetPlayer) ||
			targetPlayer.IsInValid())
		{
			this.status.RequestClearTarget(gameControlId);
			return true;
		}

		return false;
	}

	internal static float CalculateReducedCooldown(float currentCooldown, float reduceTime)
	{
		if (reduceTime <= 0.0f || currentCooldown <= MinCooldown)
		{
			return currentCooldown;
		}

		return Mathf.Clamp(currentCooldown - reduceTime, MinCooldown, currentCooldown);
	}

	internal static void ApplyAbilityButtonBonus(
		ExtremeAbilityButton? button,
		float reduceAbilityCoolTime,
		int addAbilityCount)
	{
		if (button is null)
		{
			return;
		}

		if (reduceAbilityCoolTime > 0.0f && button.State is AbilityState.CoolDown)
		{
			button.SetCooldownTimer(
				CalculateReducedCooldown(button.Timer, reduceAbilityCoolTime));
		}

		if (addAbilityCount > 0 && button.Behavior is ICountBehavior countBehavior)
		{
			countBehavior.SetAbilityCount(countBehavior.AbilityCount + addAbilityCount);
		}
	}

	private static void applyKillBonus(PlayerControl localPlayer, BrokerConfig config)
	{
		if (config.KillCoolReduceTime > 0.0f && localPlayer.killTimer > MinCooldown)
		{
			localPlayer.killTimer = CalculateReducedCooldown(
				localPlayer.killTimer,
				config.KillCoolReduceTime);
		}

		var (ability1, ability2) = ExtremeRoleManager.GetInterfaceCastedLocalRole<IRoleAbility>();
		ApplyAbilityButtonBonus(
			ability1?.Button,
			config.AbilityCoolReduceTime,
			config.AddAbilityCount);
		ApplyAbilityButtonBonus(
			ability2?.Button,
			config.AbilityCoolReduceTime,
			config.AddAbilityCount);
	}
}
