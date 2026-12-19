using System;
using System.Collections.Generic;
using System.Linq;

using Hazel;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.Event;

#nullable enable

namespace ExtremeRoles.Module.SystemType.Roles;

public class LiberalMoneyBankSystem(ILiberalOptionLoader option) : IDirtableSystemType
{
    public const ExtremeSystemType SystemType = ExtremeSystemType.LiberalMoneyBank;

    public bool IsDirty { get; private set; }
	public float Money { get; private set; } = 0.0f;
	
	public float WinMoney { get; init; } = option.GetValue<LiberalGlobalSetting, int>(LiberalGlobalSetting.WinMoney);

	private float boost = 1.0f;

	public readonly List<DeltaInfo> delta = [];
	private readonly HashSet<byte> lockedPlayerId = [];

	public class DeltaInfo(MessageReader reader)
	{
		public byte PlayerId { get; } = reader.ReadByte();
		public LiberalMoneyHistory.Reason Reason { get; } = (LiberalMoneyHistory.Reason)reader.ReadByte();

		public float Money { get; } = reader.ReadSingle();
		public float Boost { get; } = reader.ReadSingle();
		
		public bool IsDirty => this.Money > 0.0f || this.Boost > 0.0f;

		public void Serialize(MessageWriter writer)
		{
			writer.Write(this.PlayerId);
			writer.Write((byte)this.Reason);
			writer.Write(this.Money);
			writer.Write(this.Boost);
		}
	}

	public enum Ops
	{
		Add,
		Lock,
		UnLock,
	}

	public sealed class PlayerLockReleaser(byte playerId) : IDisposable
	{
		private readonly byte playerId = playerId;

		public void Dispose()
		{
			ExtremeSystemTypeManager.RpcUpdateSystemOnlyHost(
				SystemType,
				x =>
				{
					x.Write((byte)Ops.UnLock);
					x.Write(this.playerId);
				});
		}
	}

	public void MarkClean()
    {
		this.delta.Clear();
        IsDirty = false;
    }

    public void Deteriorate(float deltaTime)
    {

    }

    public void Serialize(MessageWriter writer, bool initialState)
    {
		if (this.delta.Count > 0)
        {
			lock (this.delta)
			{
				writer.WritePacked(this.delta.Count);
				foreach (var delta in this.delta)
				{
					delta.Serialize(writer);
				}
				this.delta.Clear();
			}
        }

		this.IsDirty = initialState;
	}

    public void Deserialize(MessageReader reader, bool initialState)
    {
		int size = reader.ReadPackedInt32();
		for (int i = 0; i < size; i++)
		{
			addMoney(new DeltaInfo(reader));
		}
		this.delta.Clear();
    }

    public void Reset(ResetTiming timing, PlayerControl? resetPlayer = null)
    {

    }

	public static void RpcAddMoney(
		byte playerId,
		LiberalMoneyHistory.Reason reason,
		float deltaMoney = 0.0f,
		float deltaBoost = 0.0f)
	{
		ExtremeSystemTypeManager.RpcUpdateSystemOnlyHost(
			SystemType,
			x =>
			{
				x.Write((byte)Ops.Add);
				x.Write(playerId);
				x.Write((byte)reason);
				x.Write(deltaMoney);
				x.Write(deltaBoost);
			});
	}

	public static PlayerLockReleaser GetLock(byte playerId)
	{
		ExtremeSystemTypeManager.RpcUpdateSystemOnlyHost(
			SystemType,
			x =>
			{
				x.Write((byte)Ops.Lock);
				x.Write(playerId);
			});
		return new PlayerLockReleaser(playerId);
	}

	public void UpdateSystem(PlayerControl player, MessageReader msgReader)
    {
		var ops = (Ops)msgReader.ReadByte();
		switch (ops)
		{
			case Ops.Add:
				var delta = new DeltaInfo(msgReader);
				addHosetMoney(delta);
				break;
			case Ops.Lock:
				this.lockedPlayerId.Add(msgReader.ReadByte());
				break;
			case Ops.UnLock:
				this.lockedPlayerId.Remove(msgReader.ReadByte());
				break;
		}
	}

	private void addHosetMoney(DeltaInfo delta)
	{
		// ホストのみ
		if (this.lockedPlayerId.Contains(delta.PlayerId))
		{
			return;
		}
		
		addMoney(delta);

		Helper.Logging.Debug($"まねー: {this.Money}");
		Helper.Logging.Debug($"ブースト: {this.boost}");

		lock (this.delta)
		{
			this.delta.Add(delta);
			this.IsDirty = this.delta.Any(d => d.IsDirty);
		}
	}

	private void addMoney(DeltaInfo delta)
	{
		this.boost += delta.Boost;
		float amount = this.boost * delta.Money;
		this.Money += amount;
		LiberalMoneyHistory.Add(new LiberalMoneyHistory.MoneyHistory(delta.Reason, delta.PlayerId, amount));
		
		if (MeetingHud.Instance != null)
		{
			EventManager.Instance.Invoke(ModEvent.VisualUpdate);
		}
	}
}
