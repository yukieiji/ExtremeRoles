using System.Collections.Generic;

using Hazel;

using ExtremeRoles.GameMode.RoleSelector;
using ExtremeRoles.Module.Interface;
using ExtremeRoles.Module.GameResult;
using ExtremeRoles.Module.Event;
using System.Linq;

#nullable enable

namespace ExtremeRoles.Module.SystemType.Roles;

public class LiberalMoneyBankSystem(ILiberalOptionLoader option) : IDirtableSystemType
{
    public const ExtremeSystemType SystemType = ExtremeSystemType.LiberalMoneyBank;

    public bool IsDirty { get; private set; }
	public float Money { get; private set; } = 0.0f;
	
	public float WinMoney { get; init; } = option.GetValue<LiberalGlobalSetting, int>(LiberalGlobalSetting.WinMoney);

	private float boost = 1.0f;

	public readonly List<DeltaInfo> delta = new List<DeltaInfo>();

	public class DeltaInfo(MessageReader reader)
	{
		public byte PlayerId { get; } = reader.ReadByte();
		public LiberalMoneyHistory.Reason Reason { get; } = (LiberalMoneyHistory.Reason)reader.ReadByte();

		public float Money { get; } = reader.ReadSingle();
		public float Boost { get; } = reader.ReadSingle();
		
		public bool IsDirty => this.Money > 0.0f || this.Boost > 0.0f;

		public void Serialize(MessageWriter writer)
		{
			writer.Write(this.Money);
			writer.Write(this.Boost);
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
			desirialize(reader);
		}
		this.delta.Clear();
    }

    public void Reset(ResetTiming timing, PlayerControl? resetPlayer = null)
    {

    }

	public static void RpcUpdateSystem(
		byte playerId,
		LiberalMoneyHistory.Reason reason,
		float deltaMoney = 0.0f,
		float deltaBoost = 0.0f)
	{
		ExtremeSystemTypeManager.RpcUpdateSystem(
			SystemType,
			x =>
			{
				x.Write(playerId);
				x.Write((byte)reason);
				x.Write(deltaMoney);
				x.Write(deltaBoost);
			});
	}

    public void UpdateSystem(PlayerControl player, MessageReader msgReader)
    {
		// ホストのみ
		var delta = desirialize(msgReader);

		Helper.Logging.Debug($"まねー: {this.Money}");
		Helper.Logging.Debug($"ブースト: {this.boost}");

		lock (this.delta)
		{
			this.delta.Add(delta);
			this.IsDirty = this.delta.Any(d => d.IsDirty);
		}
	}

	private DeltaInfo desirialize(MessageReader msgReader)
	{

		var delta = new DeltaInfo(msgReader);

		this.boost += delta.Boost;
		float amount = this.boost * delta.Money;
		this.Money += amount;
		LiberalMoneyHistory.Add(new LiberalMoneyHistory.MoneyHistory(delta.Reason, delta.PlayerId, amount));
		
		if (MeetingHud.Instance != null)
		{
			EventManager.Instance.Invoke(ModEvent.VisualUpdate);
		}

		return delta;
	}
}
