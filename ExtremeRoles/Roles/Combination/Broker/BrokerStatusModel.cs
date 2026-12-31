using ExtremeRoles.Module.SystemType.Roles;
using ExtremeRoles.Roles.API;
using ExtremeRoles.Roles.API.Interface.Status;

#nullable enable

namespace ExtremeRoles.Roles.Combination.Broker;

public readonly record struct BrokerConfig(
	float WantedRange,
	bool IsExcludeFakeImpostor,
	float KillCoolReduceTime,
	float AbilityCoolReduceTime,
	int AddAbilityCount,
	bool IsShowArrow,
	float ArrowUpdateCycle);

public sealed class BrokerStatusModel(BrokerConfig config, BrokerSystem system) : IStatusModel
{
	public BrokerConfig Config { get; } = config;

	private readonly BrokerSystem system = system;

	public bool TryGetCurrentTarget(int gameControlId, out BrokerSystem.WantedTarget target)
	{
		return this.system.TryGetTarget(gameControlId, out target);
	}

	public bool IsCurrentTarget(int gameControlId, byte playerId)
	{
		return this.system.IsTarget(gameControlId, playerId);
	}

	internal bool IsPartnerKillBonusTarget(
		int gameControlId,
		byte killerPlayerId,
		byte killedPlayerId)
	{
		if (!this.system.TryGetTarget(gameControlId, out BrokerSystem.WantedTarget target))
		{
			return false;
		}

		if (target.TargetPlayerId != killedPlayerId ||
			target.AssignerPlayerId == killerPlayerId)
		{
			return false;
		}

		return ExtremeRoleManager.TryGetRole(killerPlayerId, out SingleRoleBase? killerRole) &&
			killerRole.Core.Id == ExtremeRoleId.Broker &&
			killerRole.GameControlId == gameControlId;
	}

	internal void RequestSetTarget(int gameControlId, byte targetPlayerId)
	{
		this.system.RpcSetTarget(gameControlId, targetPlayerId);
	}

	internal void RequestClearTarget(int gameControlId)
	{
		this.system.RpcClearTarget(gameControlId);
		this.system.ClearTarget(gameControlId);
	}

	internal void ClearCurrentTarget(int gameControlId)
	{
		this.system.ClearTarget(gameControlId);
	}
}
