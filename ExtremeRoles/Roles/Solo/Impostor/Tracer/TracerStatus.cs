using ExtremeRoles.Roles.API.Interface.Status;
using System.Collections.Generic;

namespace ExtremeRoles.Roles.Solo.Impostor.Tracer;

public sealed class TracerStatus(float range, bool useMeetingButton, float killCoolOffset, bool effectOnAdmin) : IStatusModel, IKillCoolOffset
{
	public bool UseMeetingButton { get; } = useMeetingButton;
	public float Range { get; } = range;
	
	public float Offset { get; private set; } = 0f;

	public bool EffectOnAdmin { get; } = effectOnAdmin;

	private readonly float offset = killCoolOffset;
	private readonly List<PlayerControl> targetPlayer = [];
	private readonly HashSet<byte> targetPlayerId = [];
	
	public IReadOnlyList<PlayerControl> TargetPlayer => this.targetPlayer;

	public bool IsAdminTargetPlayer(PlayerControl player)
		=> this.EffectOnAdmin && this.IsTargetPlayer(player.PlayerId);

	public void AddOffset()
	{
		this.Offset += offset;
	}

	public void Reset()
	{
		this.Offset = 0f;
	}

	public bool IsTargetPlayer(byte playerId) => this.targetPlayerId.Contains(playerId);

	public void AddTargetPlayer(byte playerId)
	{
		if (Helper.Player.TryGetPlayerControl(playerId, out PlayerControl player))
		{
			this.targetPlayer.Add(player);
			this.targetPlayerId.Add(playerId);
		}
	}

	public void AddTargetPlayer(PlayerControl player)
	{
		this.targetPlayer.Add(player);
		this.targetPlayerId.Add(player.PlayerId);
	}

	public void RemoveTargetPlayer(byte playerId)
	{
		this.targetPlayer.RemoveAll(p => p.PlayerId == playerId);
		this.targetPlayerId.Remove(playerId);
	}
}
