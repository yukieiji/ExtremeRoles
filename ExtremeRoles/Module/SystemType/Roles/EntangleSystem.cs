using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

using Hazel;
using UnityEngine;

using ExtremeRoles.Extension.Player;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Performance;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.Combination.Entangle;

#nullable enable

namespace ExtremeRoles.Module.SystemType.Roles;

public sealed class EntangleSystem : IDirtableSystemType
{
	public const ExtremeSystemType Type = ExtremeSystemType.EntangleSystem;

	public enum Ops : byte
	{
		RequestSwap,
		CommitSwap,
		SyncSharedCount,
		SyncSharedCoolDown,
	}

	public sealed class GroupState
	{
		public int RemainingCount { get; private set; }
		public float CoolDownTimer { get; private set; }
		public float MaxCoolTime { get; private set; }
		public int StateVersion { get; private set; }

		internal GroupState(int initialCount, float maxCoolTime)
		{
			this.RemainingCount = Math.Max(0, initialCount);
			this.MaxCoolTime = Math.Max(0.0f, maxCoolTime);
			this.CoolDownTimer = this.MaxCoolTime;
			this.StateVersion = 0;
		}

		internal void Tick(float deltaTime)
		{
			if (deltaTime <= 0.0f)
			{
				return;
			}

			if (this.RemainingCount <= 0 || this.CoolDownTimer <= 0.0f)
			{
				return;
			}

			this.CoolDownTimer = Math.Max(0.0f, this.CoolDownTimer - deltaTime);
		}

		internal void CommitSwap(int nextRemainingCount)
		{
			this.RemainingCount = Math.Max(0, nextRemainingCount);
			this.CoolDownTimer = this.MaxCoolTime;
			this.StateVersion++;
		}

		internal void SetRemainingCount(int newCount)
		{
			this.RemainingCount = Math.Max(0, newCount);
		}

		internal void SetCoolDownTimer(float newCoolTime)
		{
			this.CoolDownTimer = Math.Clamp(newCoolTime, 0.0f, this.MaxCoolTime);
			this.StateVersion++;
		}

		internal void ResetCoolDown()
		{
			this.CoolDownTimer = this.MaxCoolTime;
			this.StateVersion++;
		}

		internal void SyncConfig(float maxCoolTime)
		{
			this.MaxCoolTime = Math.Max(0.0f, maxCoolTime);
			this.CoolDownTimer = this.MaxCoolTime;
			this.StateVersion++;
		}
	}

	public bool IsDirty => false;

	private readonly Dictionary<int, GroupState> groups = [];

	public static EntangleSystem Get()
	{
		return ExtremeSystemTypeManager.Instance.CreateOrGet<EntangleSystem>(Type);
	}

	internal GroupState EnsureGroup(int gameControlId, int initialCount, float maxCoolTime)
	{
		if (this.groups.TryGetValue(gameControlId, out GroupState? existing))
		{
			if (existing.MaxCoolTime <= 0.0f && maxCoolTime > 0.0f)
			{
				existing.SyncConfig(maxCoolTime);
			}
			return existing;
		}

		GroupState created = new GroupState(initialCount, maxCoolTime);
		this.groups[gameControlId] = created;
		return created;
	}

	public bool TryGetGroup(int gameControlId, [NotNullWhen(true)] out GroupState? state)
	{
		return this.groups.TryGetValue(gameControlId, out state);
	}

	public int GetRemainingCount(int gameControlId, int initialCount, float maxCoolTime)
	{
		return EnsureGroup(gameControlId, initialCount, maxCoolTime).RemainingCount;
	}

	public float GetCoolDownTimer(int gameControlId, int initialCount, float maxCoolTime)
	{
		return EnsureGroup(gameControlId, initialCount, maxCoolTime).CoolDownTimer;
	}

	internal void RpcRequestSwap(
		int gameControlId,
		byte callerPlayerId,
		byte targetPlayerId)
	{
		ExtremeSystemTypeManager.RpcUpdateSystemOnlyHost(
			Type,
			writer =>
			{
				writer.Write((byte)Ops.RequestSwap);
				writer.WritePacked(gameControlId);
				writer.Write(callerPlayerId);
				writer.Write(targetPlayerId);
			});
	}

	internal void RpcCommitSwap(
		int gameControlId,
		byte callerPlayerId,
		byte targetPlayerId,
		Vector2 callerPos,
		Vector2 targetPos,
		int nextRemainingCount)
	{
		ExtremeSystemTypeManager.RpcUpdateSystem(
			Type,
			writer =>
			{
				writer.Write((byte)Ops.CommitSwap);
				writer.WritePacked(gameControlId);
				writer.Write(callerPlayerId);
				writer.Write(targetPlayerId);
				writer.Write(callerPos.x);
				writer.Write(callerPos.y);
				writer.Write(targetPos.x);
				writer.Write(targetPos.y);
				writer.WritePacked(nextRemainingCount);
			});
	}

	internal void RpcSyncSharedCount(int gameControlId, int newCount)
	{
		int clamped = Math.Max(0, newCount);
		ExtremeSystemTypeManager.RpcUpdateSystem(
			Type,
			writer =>
			{
				writer.Write((byte)Ops.SyncSharedCount);
				writer.WritePacked(gameControlId);
				writer.WritePacked(clamped);
			});
	}

	internal void RpcSyncSharedCoolDown(int gameControlId, float newCoolTime)
	{
		float clamped = Math.Max(0.0f, newCoolTime);
		ExtremeSystemTypeManager.RpcUpdateSystem(
			Type,
			writer =>
			{
				writer.Write((byte)Ops.SyncSharedCoolDown);
				writer.WritePacked(gameControlId);
				writer.Write(clamped);
			});
	}

	public void UpdateSystem(PlayerControl player, MessageReader msgReader)
	{
		Ops ops = (Ops)msgReader.ReadByte();
		switch (ops)
		{
			case Ops.RequestSwap:
				int reqGroupId = msgReader.ReadPackedInt32();
				byte reqCallerId = msgReader.ReadByte();
				byte reqTargetId = msgReader.ReadByte();
				handleRequestSwap(player, reqGroupId, reqCallerId, reqTargetId);
				break;
			case Ops.CommitSwap:
				int commitGroupId = msgReader.ReadPackedInt32();
				byte commitCallerId = msgReader.ReadByte();
				byte commitTargetId = msgReader.ReadByte();
				Vector2 callerPos = new Vector2(msgReader.ReadSingle(), msgReader.ReadSingle());
				Vector2 targetPos = new Vector2(msgReader.ReadSingle(), msgReader.ReadSingle());
				int nextRemainingCount = msgReader.ReadPackedInt32();
				ApplyCommitSwap(
					commitGroupId,
					commitCallerId,
					commitTargetId,
					callerPos,
					targetPos,
					nextRemainingCount);
				break;
			case Ops.SyncSharedCount:
				int countGroupId = msgReader.ReadPackedInt32();
				int newCount = msgReader.ReadPackedInt32();
				applySyncSharedCount(player, countGroupId, newCount);
				break;
			case Ops.SyncSharedCoolDown:
				int coolGroupId = msgReader.ReadPackedInt32();
				float newCoolTime = msgReader.ReadSingle();
				applySyncSharedCoolDown(player, coolGroupId, newCoolTime);
				break;
			default:
				break;
		}
	}

	internal void ApplyCommitSwap(
		int gameControlId,
		byte callerPlayerId,
		byte targetPlayerId,
		Vector2 callerPos,
		Vector2 targetPos,
		int nextRemainingCount)
	{
		if (!GameProgressSystem.IsTaskPhase)
		{
			return;
		}

		if (callerPlayerId == targetPlayerId)
		{
			return;
		}

		if (!Player.TryGetPlayerControl(callerPlayerId, out PlayerControl? caller) ||
			!Player.TryGetPlayerControl(targetPlayerId, out PlayerControl? target))
		{
			return;
		}

		if (!isSameEntangleGroup(callerPlayerId, targetPlayerId, gameControlId))
		{
			return;
		}

		if (!EntangleAbilityHandler.IsSwappablePlayer(caller) ||
			!EntangleAbilityHandler.IsSwappablePlayer(target))
		{
			return;
		}

		PlayerControl localPlayer = PlayerControl.LocalPlayer;
		if (localPlayer != null &&
			(localPlayer.PlayerId == callerPlayerId || localPlayer.PlayerId == targetPlayerId) &&
			Minigame.Instance != null)
		{
			Minigame.Instance.ForceClose();
		}

		RPCOperator.UncheckedSnapTo(callerPlayerId, targetPos);
		RPCOperator.UncheckedSnapTo(targetPlayerId, callerPos);

		GroupState? state = getOrCreateGroupFromRoles(gameControlId, nextRemainingCount);
		state?.CommitSwap(nextRemainingCount);
	}

	public void Deteriorate(float deltaTime)
	{
		if (!GameProgressSystem.IsTaskPhase || ButtonLockSystem.IsAbilityButtonLock())
		{
			return;
		}

		ensureGroupsFromGameRoles();

		foreach (var (gameControlId, state) in this.groups)
		{
			if (countAliveMembers(gameControlId) >= 2)
			{
				state.Tick(deltaTime);
			}
		}
	}

	public void Reset(ResetTiming timing, PlayerControl? resetPlayer = null)
	{
		// 会議開始時に最大値へリセットすれば会議中・追放中は IsTaskPhase == false で減算されないため、
		// 追放演出の有無に関わらず次タスクフェーズ開始時に最大値から再開できる。
		if (timing is not ResetTiming.MeetingStart)
		{
			return;
		}

		foreach (var (_, state) in this.groups)
		{
			state.ResetCoolDown();
		}
	}

	public void MarkClean()
	{
	}

	public void Serialize(MessageWriter writer, bool initialState)
	{
	}

	public void Deserialize(MessageReader reader, bool initialState)
	{
	}

	private void handleRequestSwap(
		PlayerControl sender,
		int gameControlId,
		byte callerPlayerId,
		byte targetPlayerId)
	{
		if (AmongUsClient.Instance != null && !AmongUsClient.Instance.AmHost)
		{
			return;
		}

		if (!GameProgressSystem.IsTaskPhase)
		{
			return;
		}

		if (sender == null ||
			sender.PlayerId != callerPlayerId ||
			callerPlayerId == targetPlayerId)
		{
			return;
		}

		if (!Player.TryGetPlayerControl(callerPlayerId, out PlayerControl? caller) ||
			!Player.TryGetPlayerControl(targetPlayerId, out PlayerControl? target))
		{
			return;
		}

		if (!isSameEntangleGroup(callerPlayerId, targetPlayerId, gameControlId))
		{
			return;
		}

		if (!EntangleAbilityHandler.IsSwappablePlayer(caller) ||
			!EntangleAbilityHandler.IsSwappablePlayer(target))
		{
			return;
		}

		GroupState? state = getOrCreateGroupFromRoles(gameControlId, 0);
		if (state is null || state.RemainingCount <= 0 || state.CoolDownTimer > 0.0f)
		{
			return;
		}

		Vector2 callerPos = caller.GetTruePosition();
		Vector2 targetPos = target.GetTruePosition();
		RpcCommitSwap(
			gameControlId,
			callerPlayerId,
			targetPlayerId,
			callerPos,
			targetPos,
			state.RemainingCount - 1);
	}

	private void applySyncSharedCount(
		PlayerControl sender,
		int gameControlId,
		int newCount)
	{
		if (!GameProgressSystem.IsTaskPhase || sender == null)
		{
			return;
		}

		if (!isEntangleInGroup(sender.PlayerId, gameControlId))
		{
			return;
		}

		GroupState? state = getOrCreateGroupFromRoles(gameControlId, newCount);
		state?.SetRemainingCount(newCount);
	}

	private void applySyncSharedCoolDown(
		PlayerControl sender,
		int gameControlId,
		float newCoolTime)
	{
		if (!GameProgressSystem.IsTaskPhase || sender == null)
		{
			return;
		}

		if (!isEntangleInGroup(sender.PlayerId, gameControlId))
		{
			return;
		}

		GroupState? state = getOrCreateGroupFromRoles(gameControlId, 0);
		state?.SetCoolDownTimer(newCoolTime);
	}

	private GroupState? getOrCreateGroupFromRoles(int gameControlId, int fallbackCount)
	{
		if (this.groups.TryGetValue(gameControlId, out GroupState? existing))
		{
			if (existing.MaxCoolTime <= 0.0f)
			{
				if (tryResolveGroupConfig(gameControlId, out _, out float resolvedCool) &&
					resolvedCool > 0.0f)
				{
					existing.SyncConfig(resolvedCool);
				}
			}
			return existing;
		}

		if (tryResolveGroupConfig(gameControlId, out int initialCount, out float maxCoolTime))
		{
			GroupState created = new GroupState(initialCount, maxCoolTime);
			this.groups[gameControlId] = created;
			return created;
		}

		GroupState fallback = new GroupState(fallbackCount, 0.0f);
		this.groups[gameControlId] = fallback;
		return fallback;
	}

	private void ensureGroupsFromGameRoles()
	{
		lock (ExtremeRoleManager.GameRole)
		{
			foreach (var (_, role) in ExtremeRoleManager.GameRole)
			{
				if (ExtremeRoleManager.TrySafeCast<EntangleRole>(role, out var entangleRole))
				{
					EnsureGroup(
						entangleRole.GameControlId,
						entangleRole.InitialAbilityCount,
						entangleRole.AbilityCoolTime);
				}
			}
		}
	}

	private static bool tryResolveGroupConfig(
		int gameControlId,
		out int initialCount,
		out float maxCoolTime)
	{
		initialCount = 0;
		maxCoolTime = 0.0f;

		lock (ExtremeRoleManager.GameRole)
		{
			foreach (var (_, role) in ExtremeRoleManager.GameRole)
			{
				if (ExtremeRoleManager.TrySafeCast<EntangleRole>(role, out var entangleRole) &&
					entangleRole.GameControlId == gameControlId &&
					entangleRole.AbilityCoolTime > 0.0f)
				{
					initialCount = entangleRole.InitialAbilityCount;
					maxCoolTime = entangleRole.AbilityCoolTime;
					return true;
				}
			}
		}

		return false;
	}

	private static bool isEntangleInGroup(byte playerId, int gameControlId)
	{
		lock (ExtremeRoleManager.GameRole)
		{
			return
				ExtremeRoleManager.TryGetSafeCastedRole<EntangleRole>(playerId, out var role) &&
				role.GameControlId == gameControlId;
		}
	}

	private static bool isSameEntangleGroup(
		byte callerPlayerId,
		byte targetPlayerId,
		int gameControlId)
	{
		lock (ExtremeRoleManager.GameRole)
		{
			return
				ExtremeRoleManager.TryGetSafeCastedRole<EntangleRole>(callerPlayerId, out var callerRole) &&
				ExtremeRoleManager.TryGetSafeCastedRole<EntangleRole>(targetPlayerId, out var targetRole) &&
				callerRole.GameControlId == gameControlId &&
				targetRole.GameControlId == gameControlId;
		}
	}

	private static int countAliveMembers(int gameControlId)
	{
		int count = 0;

		lock (ExtremeRoleManager.GameRole)
		{
			foreach (PlayerControl player in PlayerCache.AllPlayerControl)
			{
				if (player.IsAlive() &&
					ExtremeRoleManager.TryGetSafeCastedRole<EntangleRole>(player.PlayerId, out var role) &&
					role.GameControlId == gameControlId)
				{
					count++;
				}
			}
		}

		return count;
	}
}
