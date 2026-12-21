using ExtremeRoles.Roles.API.Interface.Status;

#nullable enable

namespace ExtremeRoles.Roles.Solo.Crewmate.CatPilgrim;

public readonly record struct CatPilgrimConfig(
	float AwakeTaskGage,
	float AbilityAwakeTaskGage,
	float ReviveDelayTime,
	float ActiveTime,
	float MoveSpeed,
	int MaxKillCount,
	int KillRange,
	bool AwakeHasOtherVision,
	bool ReviveHasOtherVision,
	float ReviveVision,
	bool ReviveApplyEnvironmentVisionEffect);

public enum RevivePhase : byte
{
	BeforeAbilityAwake,
	Ready,
	WaitingToRevive,
	Haunting,
	Consumed,
}

public sealed class CatPilgrimStatusModel : IStatusModel
{
	public CatPilgrimConfig Config { get; }

	public bool IsAwake { get; private set; }

	public RevivePhase Phase { get; private set; }

	public float RemainingHauntTime { get; private set; }

	public int RemainingKillCount { get; private set; }

	public bool CanKill => this.Phase == RevivePhase.Haunting && this.RemainingKillCount > 0;

	public bool IsBlockInfo => this.Phase == RevivePhase.WaitingToRevive;

	public CatPilgrimStatusModel(CatPilgrimConfig config)
	{
		this.Config = config;
		this.IsAwake = config.AwakeTaskGage <= 0.0f;
		this.Phase = config.AbilityAwakeTaskGage <= 0.0f
			? RevivePhase.Ready
			: RevivePhase.BeforeAbilityAwake;
		this.RemainingHauntTime = 0.0f;
		this.RemainingKillCount = 0;
	}

	internal bool TryAwake(float taskGage)
	{
		if (this.IsAwake || taskGage < this.Config.AwakeTaskGage)
		{
			return false;
		}

		this.IsAwake = true;
		return true;
	}

	internal bool TryPromoteToReady(float taskGage)
	{
		if (this.Phase != RevivePhase.BeforeAbilityAwake || taskGage < this.Config.AbilityAwakeTaskGage)
		{
			return false;
		}

		this.Phase = RevivePhase.Ready;
		return true;
	}

	internal void StartWaitingToRevive()
	{
		if (this.Phase != RevivePhase.Ready)
		{
			return;
		}

		this.Phase = RevivePhase.WaitingToRevive;
	}

	internal void StartHaunting()
	{
		if (this.Phase != RevivePhase.WaitingToRevive)
		{
			return;
		}

		this.Phase = RevivePhase.Haunting;
		this.RemainingHauntTime = this.Config.ActiveTime;
		this.RemainingKillCount = this.Config.MaxKillCount;
	}

	internal bool TryConsumeKill()
	{
		if (!this.CanKill)
		{
			return false;
		}

		this.RemainingKillCount--;
		return true;
	}

	internal bool TickHauntTimer(float deltaTime)
	{
		if (this.Phase != RevivePhase.Haunting)
		{
			return false;
		}

		this.RemainingHauntTime -= deltaTime;
		if (this.RemainingHauntTime <= 0.0f)
		{
			this.RemainingHauntTime = 0.0f;
			return true;
		}

		return false;
	}

	internal void Consume()
	{
		this.Phase = RevivePhase.Consumed;
		this.RemainingHauntTime = 0.0f;
		this.RemainingKillCount = 0;
	}
}
