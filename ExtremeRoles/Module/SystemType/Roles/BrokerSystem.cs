using System.Collections.Generic;

using Hazel;

using ExtremeRoles.Extension.Player;
using ExtremeRoles.Helper;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Roles;
using ExtremeRoles.Roles.API;

#nullable enable

namespace ExtremeRoles.Module.SystemType.Roles;

public sealed class BrokerSystem : IDirtableSystemType
{
	public const ExtremeSystemType Type = ExtremeSystemType.BrokerSystem;

	public readonly record struct WantedTarget(byte TargetPlayerId, byte AssignerPlayerId);

	public enum Ops : byte
	{
		SetTarget,
		ClearTarget,
	}

	public bool IsDirty { get; private set; }

	private readonly Dictionary<int, WantedTarget> wantedTargets = [];

	public static BrokerSystem GetOrRegister()
	{
		return ExtremeSystemTypeManager.Instance.CreateOrGet<BrokerSystem>(Type);
	}

	public void RpcSetTarget(int gameControlId, byte targetPlayerId)
	{
		ExtremeSystemTypeManager.RpcUpdateSystemOnlyHost(
			Type,
			writer =>
			{
				writer.Write((byte)Ops.SetTarget);
				writer.WritePacked(gameControlId);
				writer.Write(targetPlayerId);
			});
	}

	public void RpcClearTarget(int gameControlId)
	{
		ExtremeSystemTypeManager.RpcUpdateSystemOnlyHost(
			Type,
			writer =>
			{
				writer.Write((byte)Ops.ClearTarget);
				writer.WritePacked(gameControlId);
			});
	}

	public bool TryGetTarget(int gameControlId, out WantedTarget target)
	{
		return this.wantedTargets.TryGetValue(gameControlId, out target);
	}

	public bool IsTarget(int gameControlId, byte playerId)
	{
		return this.wantedTargets.TryGetValue(gameControlId, out WantedTarget target) &&
			target.TargetPlayerId == playerId;
	}

	internal void SetTarget(int gameControlId, byte targetPlayerId, byte assignerPlayerId)
	{
		this.wantedTargets[gameControlId] = new WantedTarget(targetPlayerId, assignerPlayerId);
	}

	internal void ClearTarget(int gameControlId)
	{
		this.wantedTargets.Remove(gameControlId);
	}

	public void MarkClean()
	{
		this.IsDirty = false;
	}

	public void Serialize(MessageWriter writer, bool initialState)
	{
		writer.WritePacked(this.wantedTargets.Count);
		foreach (var (gameControlId, target) in this.wantedTargets)
		{
			writer.WritePacked(gameControlId);
			writer.Write(target.TargetPlayerId);
			writer.Write(target.AssignerPlayerId);
		}

		this.IsDirty = initialState;
	}

	public void Deserialize(MessageReader reader, bool initialState)
	{
		this.wantedTargets.Clear();
		int count = reader.ReadPackedInt32();
		for (int i = 0; i < count; i++)
		{
			int gameControlId = reader.ReadPackedInt32();
			byte targetPlayerId = reader.ReadByte();
			byte assignerPlayerId = reader.ReadByte();
			this.wantedTargets[gameControlId] = new WantedTarget(targetPlayerId, assignerPlayerId);
		}
	}

	public void UpdateSystem(PlayerControl player, MessageReader msgReader)
	{
		if (player == null)
		{
			return;
		}

		Ops ops = (Ops)msgReader.ReadByte();
		switch (ops)
		{
			case Ops.SetTarget:
				int setControlId = msgReader.ReadPackedInt32();
				byte targetPlayerId = msgReader.ReadByte();
				if (!isBrokerInGroup(player.PlayerId, setControlId))
				{
					return;
				}

				SetTarget(setControlId, targetPlayerId, player.PlayerId);
				this.IsDirty = true;
				break;
			case Ops.ClearTarget:
				int clearControlId = msgReader.ReadPackedInt32();
				if (!isBrokerInGroup(player.PlayerId, clearControlId))
				{
					return;
				}

				if (this.wantedTargets.Remove(clearControlId))
				{
					this.IsDirty = true;
				}
				break;
			default:
				break;
		}
	}

	public void Reset(ResetTiming timing, PlayerControl? resetPlayer = null)
	{
		if (timing is not (ResetTiming.MeetingEnd or ResetTiming.ExiledEnd) ||
			AmongUsClient.Instance == null ||
			!AmongUsClient.Instance.AmHost)
		{
			return;
		}

		List<int> removeKeys = [];
		foreach (var (gameControlId, target) in this.wantedTargets)
		{
			if (!Player.TryGetPlayerControl(target.TargetPlayerId, out PlayerControl? targetPlayer) ||
				targetPlayer.IsInValid())
			{
				removeKeys.Add(gameControlId);
			}
		}

		if (removeKeys.Count == 0)
		{
			return;
		}

		foreach (int key in removeKeys)
		{
			this.wantedTargets.Remove(key);
		}

		this.IsDirty = true;
	}

	private static bool isBrokerInGroup(byte playerId, int gameControlId)
	{
		return ExtremeRoleManager.TryGetRole(playerId, out SingleRoleBase? role) &&
			role.Core.Id == ExtremeRoleId.Broker &&
			role.GameControlId == gameControlId;
	}
}
