using System;
using System.Collections.Generic;

using UnityEngine;

using ExtremeRoles.Extension.Player;
using ExtremeRoles.Module;
using ExtremeRoles.Module.Ability;
using ExtremeRoles.Module.CustomMonoBehaviour.Minigames;
using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles.API.Interface.Ability;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Entangle;

public sealed class EntangleAbilityHandler : IAbility
{
	private readonly EntangleStatusModel status;
	private readonly EntangleSystem system;
	private bool hasLastSyncedTimer;
	private float lastSyncedTimer;
	private int lastObservedStateVersion;

	public EntangleAbilityHandler(
		EntangleStatusModel status,
		EntangleSystem system)
	{
		this.status = status;
		this.system = system;
		this.hasLastSyncedTimer = false;
		this.lastSyncedTimer = 0.0f;
		this.lastObservedStateVersion = -1;
	}

	public static bool IsSwappablePlayer(PlayerControl? player)
	{
		if (player == null ||
			!player.IsAlive() ||
			player.inVent ||
			player.onLadder ||
			player.inMovingPlat ||
			!player.moveable)
		{
			return false;
		}

		return !ExtremeSpawnSelectorMinigame.IsCloseWaitPos(player.GetTruePosition());
	}

	public List<PlayerControl> GetAlivePartners(int gameControlId, byte selfPlayerId)
	{
		List<PlayerControl> partners = [];

		foreach (PlayerControl player in PlayerCache.AllPlayerControl)
		{
			if (isAlivePartner(player, gameControlId, selfPlayerId))
			{
				partners.Add(player);
			}
		}

		return partners;
	}

	public bool HasAlivePartner(PlayerControl? localPlayer, int gameControlId)
	{
		if (localPlayer == null)
		{
			return false;
		}

		byte selfId = localPlayer.PlayerId;
		foreach (PlayerControl player in PlayerCache.AllPlayerControl)
		{
			if (isAlivePartner(player, gameControlId, selfId))
			{
				return true;
			}
		}

		return false;
	}

	public bool HasSwappablePartner(PlayerControl? localPlayer, int gameControlId)
	{
		if (localPlayer == null)
		{
			return false;
		}

		byte selfId = localPlayer.PlayerId;
		foreach (PlayerControl player in PlayerCache.AllPlayerControl)
		{
			if (isAlivePartner(player, gameControlId, selfId) && IsSwappablePlayer(player))
			{
				return true;
			}
		}

		return false;
	}

	public void RefreshPartnerStatus(PlayerControl? localPlayer, int gameControlId)
	{
		if (localPlayer == null)
		{
			this.status.UpdatePartnerStatus(false, false);
			return;
		}

		byte selfId = localPlayer.PlayerId;
		bool hasAlive = false;
		bool hasSwappable = false;

		foreach (PlayerControl player in PlayerCache.AllPlayerControl)
		{
			if (!isAlivePartner(player, gameControlId, selfId))
			{
				continue;
			}

			hasAlive = true;
			if (IsSwappablePlayer(player))
			{
				hasSwappable = true;
				break;
			}
		}

		this.status.UpdatePartnerStatus(hasAlive, hasSwappable);
	}

	public int GetRemainingCount(int gameControlId)
	{
		return this.system.GetRemainingCount(
			gameControlId,
			this.status.InitialAbilityCount,
			this.status.AbilityCoolTime);
	}

	public float GetCoolDownTimer(int gameControlId)
	{
		return this.system.GetCoolDownTimer(
			gameControlId,
			this.status.InitialAbilityCount,
			this.status.AbilityCoolTime);
	}

	public bool IsAbilityUse(PlayerControl? localPlayer, int gameControlId)
	{
		if (localPlayer == null ||
			!localPlayer.IsAlive() ||
			!localPlayer.CanMove ||
			!IsSwappablePlayer(localPlayer))
		{
			return false;
		}

		if (GetRemainingCount(gameControlId) <= 0)
		{
			return false;
		}

		return HasSwappablePartner(localPlayer, gameControlId);
	}

	public bool ExecuteSwap(PlayerControl? localPlayer, int gameControlId)
	{
		if (localPlayer == null ||
			!localPlayer.IsAlive() ||
			!localPlayer.CanMove ||
			!IsSwappablePlayer(localPlayer))
		{
			return false;
		}

		if (GetRemainingCount(gameControlId) <= 0)
		{
			return false;
		}

		if (GetCoolDownTimer(gameControlId) > 0.0f)
		{
			return false;
		}

		byte selfId = localPlayer.PlayerId;
		bool hasAlive = false;
		List<PlayerControl> swappablePartners = [];

		foreach (PlayerControl player in PlayerCache.AllPlayerControl)
		{
			if (!isAlivePartner(player, gameControlId, selfId))
			{
				continue;
			}

			hasAlive = true;
			if (IsSwappablePlayer(player))
			{
				swappablePartners.Add(player);
			}
		}

		this.status.UpdatePartnerStatus(hasAlive, swappablePartners.Count > 0);
		if (swappablePartners.Count == 0)
		{
			return false;
		}

		PlayerControl target = swappablePartners[RandomGenerator.Instance.Next(swappablePartners.Count)];
		this.system.RpcRequestSwap(
			gameControlId,
			selfId,
			target.PlayerId);

		return true;
	}

	internal void SyncSharedCountFromExternal(int gameControlId, int newCount)
	{
		int clamped = Math.Max(0, newCount);
		int current = GetRemainingCount(gameControlId);
		if (current != clamped)
		{
			this.system.RpcSyncSharedCount(gameControlId, clamped);
		}
	}

	internal void SyncButtonTimer(
		ExtremeAbilityButton? button,
		int gameControlId,
		float deltaTime)
	{
		if (button is null)
		{
			return;
		}

		EntangleSystem.GroupState state = this.system.EnsureGroup(
			gameControlId,
			this.status.InitialAbilityCount,
			this.status.AbilityCoolTime);

		if (this.hasLastSyncedTimer &&
			this.lastObservedStateVersion == state.StateVersion &&
			button.State is AbilityState.CoolDown)
		{
			float allowedDrift = Math.Max(deltaTime * 2.0f, 0.25f);
			if (button.Timer < this.lastSyncedTimer - allowedDrift ||
				button.Timer > this.lastSyncedTimer + 0.25f)
			{
				this.system.RpcSyncSharedCoolDown(gameControlId, button.Timer);
				button.SetCooldownTimer(state.CoolDownTimer);
				this.lastObservedStateVersion = state.StateVersion;
				this.lastSyncedTimer = state.CoolDownTimer;
				this.hasLastSyncedTimer = true;
				return;
			}
		}

		button.SetCooldownTimer(state.CoolDownTimer);
		this.lastSyncedTimer = state.CoolDownTimer;
		this.lastObservedStateVersion = state.StateVersion;
		this.hasLastSyncedTimer = true;
	}

	private static bool isAlivePartner(PlayerControl player, int gameControlId, byte selfPlayerId)
	{
		return
			player.IsAlive() &&
			player.PlayerId != selfPlayerId &&
			ExtremeRoleManager.TryGetSafeCastedRole<EntangleRole>(player.PlayerId, out var partnerRole) &&
			partnerRole.GameControlId == gameControlId;
	}
}
